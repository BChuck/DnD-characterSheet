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
globalThis.fetch = async (_, request) => {
    if (!shared) return new Response("missing", {status:404});
    if (offline) throw new TypeError("Network down");
    if (request.method === "PUT") {
        assert.equal(request.headers["If-Match"], String(revision));
        records = JSON.parse(request.body);
        revision++;
        if (lost) throw new TypeError("Lost acknowledgment");
        return new Response("saved");
    }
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
    offline = true;
    await api.write(key,make(28));
    await api.write(key,make(29));
    assert.equal(await api.read(key),make(29));
    offline = false;
    records[group] = "unrelated";
    const restarted = await import(storage+"#restarted");
    assert.equal(await restarted.read(key),make(29));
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
    shared = false;
    await check(await import(storage+"#local"));
    console.log("Local and shared versions, undo, linked inventory, deletion, retention, offline recovery and conflicts passed.");
} catch (error) { console.error(error.message.slice(0,400)); process.exitCode = 1; }
