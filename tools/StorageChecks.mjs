// Run with node tools/StorageChecks.mjs. No real files or hosts are written.
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
const source = name => readFile(new URL("../wwwroot/" + name, import.meta.url), "utf8");
const asModule = code => "data:text/javascript;base64," + Buffer.from(code).toString("base64");
const history = asModule(await source("characterHistory.js"));
const storage = asModule((await source("characterStorage.js")).replace("./characterHistory.js", history));
globalThis.window = globalThis;
globalThis.document = { baseURI:"http://localhost/", querySelectorAll:()=>[], hidden:false };
globalThis.localStorage = Object.create({
    getItem(key) { return this[key] ?? null; },
    setItem(key,value) { this[key] = value; },
    removeItem(key) { delete this[key]; }
});
const key = "dnd-character-sheet:character:123";
const group = "dnd-character-sheet:group-inventory";
const make = n => JSON.stringify({ Id:"123", Sheet:{Name:"Test",CharacterLevel:3}, SavedAt:new Date(n).toISOString(), hp:n });
let records = {}, revision = 1, offline = false, lost = false, shared = true;
let rejectPut = false;
let concurrentWrites = 0;
globalThis.fetch = async (_, request) => {
    if (!shared) return new Response("missing", {status:404});
    if (offline) throw new TypeError("Network down");
    if (request.method === "PUT") {
        if (rejectPut) return new Response("busy", {status:503});
        if (request.headers["If-Match"] !== String(revision))
            return new Response("Stale revision", {status:412});
        if (concurrentWrites > 0) {
            records[group] = String(--concurrentWrites);
            revision++;
            return new Response("changed", {status:412});
        }
        records = JSON.parse(request.body);
        revision++;
        if (lost) throw new TypeError("Lost acknowledgment");
        return new Response("saved");
    }
    if (request.headers["If-None-Match"] === String(revision))
        return new Response(null, {status:304});
    return new Response(JSON.stringify(records),{headers:{"content-type":"application/json",ETag:String(revision)}});
};
async function check(api) {
    await api.write(key,make(1));
    await api.write(key,make(2));
    const [original] = await api.historyList(key);
    await api.restoreCharacter(key,original.id,original.id);
    assert.equal(JSON.parse(await api.read(key)).hp,1);
    await assert.rejects(api.restoreCharacter(key,original.id,original.id));
    const [undo] = await api.historyList(key);
    await api.restoreCharacter(key,undo.id,undo.id);
    assert.equal(JSON.parse(await api.read(key)).hp,2);
    await api.write(group,"A");
    await api.tryTransferInventory(key,await api.read(key),make(3),group,"A","B",true);
    const [transfer] = await api.historyList(key);
    assert(transfer.linked);
    await api.restoreCharacter(key,transfer.id,transfer.id);
    assert.equal(await api.read(group),"A");
    assert.equal(JSON.parse(await api.read(key)).hp,2);
    await api.tryTransferInventory(key,await api.read(key),make(4),group,"A","B",true);
    const [other] = await api.historyList(key);
    await api.write(group,"C");
    await assert.rejects(api.restoreCharacter(key,other.id,other.id));
    assert.equal(await api.read(group),"C");
    assert.equal(await api.read(key),make(4));
    for(let n=5;n<=27;n++) await api.write(key,make(n));
    assert.equal((await api.historyList(key)).length,20);
    await api.remove(key);
    const [deleted] = await api.historyList(null);
    await api.restoreCharacter(key,deleted.id,deleted.id);
    assert.equal(JSON.parse(await api.read(key)).hp,27);
}
try {
    const api = await import(storage);
    await check(api);
    const room = group + ":journal-test";
    const initialLoot = JSON.stringify({Items:[], Coins:{Gold:42}});
    assert.equal(await api.journalRoom(room,initialLoot,"first"),"first");
    assert.equal(await api.journalRoom(room,initialLoot,"second"),"first");
    assert.equal(JSON.parse(await api.read(room)).Coins.Gold,42);
    // Two host saves may share a millisecond. Do not let the older tab overwrite the newer save.
    const fastKey = key + "4";
    const sheet = {Name:"Test", Scores:[10], Equipment:{Items:[],Gold:0}};
    const makeFast = (stamp, party) => JSON.stringify({Id:"1234",SavedAt:stamp,Sheet:{...sheet, Party:party},PendingSave:{Id:"test"}});
    await api.write(fastKey,makeFast("2026-01-01T00:00:00.1234Z","First"));
    const changed = makeFast("2026-01-01T00:00:02Z","Second");
    assert.equal(await api.updateCharacter(fastKey,changed,JSON.stringify(sheet),"2026-01-01T00:00:00.1233000+00:00"),null);
    const moved = JSON.parse(await api.updateCharacter(fastKey,changed,JSON.stringify(sheet),"2026-01-01T00:00:00.1234000+00:00"));
    assert.equal(moved.Sheet.Party, "Second");
    assert.equal(moved.PendingSave,undefined);
    const restored = await api.read(key);
    concurrentWrites = 4;
    assert.equal(await api.tryReplace(key, restored, make(28)), true);
    assert.equal(records[group], "0");
    assert.equal(await api.tryReplace(key, restored, make(29)), false);
    offline = true;
    await api.write(key,make(28.5));
    await api.write(key,make(29));
    assert.equal(await api.read(key),make(29));
    offline = false;
    // GET succeeds but the recovery PUT fails. A new tab must still see the draft.
    rejectPut = true;
    const otherTab = await import(storage+"#otherTab");
    assert.equal(await otherTab.read(key), make(29));
    offline = true;
    await api.write(key,make(29.25));
    assert.equal(await otherTab.read(key), make(29.25));
    assert.equal(await otherTab.tryReplace(key,make(29),make(30)),false);
    offline = rejectPut = false;
    records[group] = "unrelated";
    const restarted = await import(storage+"#restarted");
    // The first operation on reconnect can itself be another save.
    await restarted.write(key,make(29.5));
    assert.equal(await restarted.read(key),make(29.5));
    assert.equal(records[group],"unrelated");
    lost = true;
    await api.write(key,make(30));
    lost = false;
    const last = revision;
    assert.equal(await api.read(key),make(30));
    assert.equal(revision,last);
    offline = true;
    await api.write(key,make(31));
    offline = false;
    records[key] = make(32);
    await assert.rejects(api.write(key,make(33)));
    assert.equal(records[key],make(32));
    assert.ok(localStorage.getItem("sheet-recovery-v1"));
    localStorage.removeItem("sheet-recovery-v1");
    // Independent app modules simulate four players racing the same repository.
    const clients = await Promise.all(Array.from({length:4}, (_,i) => import(storage+"#player"+i)));
    await Promise.all(clients.map(async (client,i) => {
        const id = key+"-session-"+i;
        await client.write(id,make(0));
        for (let turn=1; turn<=100; turn++)
            assert.equal(await client.tryReplace(id,make(turn-1),make(turn)),true);
        assert.equal((await client.historyList(id)).length,20);
    }));
    for (let i=0;i<clients.length;i++) assert.equal(records[key+"-session-"+i],make(100));
    const sameSave = key+"-session-0";
    const results = await Promise.all(clients.map((client,i) => client.tryReplace(sameSave,make(100),make(101+i))));
    assert.equal(results.filter(Boolean).length,1);
    assert.equal(records[sameSave],make(101+results.indexOf(true)));
    console.log("Four clients, 400 updates and one winner for a contested save passed.");
    shared = false;
    await check(await import(storage+"#local"));
    console.log("Local and shared versions, undo, linked inventory, deletion, retention, offline recovery and conflicts passed.");
} catch (error) { console.error(error.message.slice(0,400)); process.exitCode = 1; }
