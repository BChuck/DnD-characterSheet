import { snapshotChanges, summaries, restoreVersion } from "./characterHistory.js";

let storage = window.localStorage;
const endpoint = new URL("__repository", document.baseURI);
let mode;

async function repository(revisionHint) {
    const headers = revisionHint ? { "If-None-Match": revisionHint } : {};
    const response = await fetch(endpoint, { cache: "no-store", headers, signal: AbortSignal.timeout(10000) });
    if (response.status === 304 && revisionHint) return null;
    if ([502, 503, 504].includes(response.status)) throw new TypeError("Host temporarily unavailable.");
    const revision = response.headers.get("ETag");
    if (!revision || !response.headers.get("Content-Type")?.startsWith("application/json")) {
        if (mode === true || (response.status !== 404 && !response.ok))
            throw new Error("The shared repository is unavailable.");
        return null;
    }
    if (!response.ok) throw new Error("The shared repository is unavailable.");
    return { revision, records: await response.json() };
}

// Report the outcome of the actual storage transaction, including optimistic conflicts.
let pending = 0;
let lastWrite = "";
let connected;
function renderStatus() {
    if (typeof document === "undefined") return;
    const connection = mode === false ? "Local browser" :
        connected === false ? "Disconnected" : connected ? "Connected" : "Checking…";
    const action = conflict ? "Sync conflict" : hasDraft() ? "Pending sync" : pending ? "Saving…" : lastWrite;
    for (const bar of document.querySelectorAll("sync-recovery")) {
        bar.hidden = !hasDraft();
        bar.querySelector("span").textContent = conflict
            ? "Another device changed this save. Your pending changes are kept on this device. Download them before choosing the host version."
            : "Changes saved on this device. Retrying automatically when connected. Keep this browser’s data until synced.";
    }
    for (const badge of document.querySelectorAll("save-status")) {
        badge.textContent = [connection, action].filter(Boolean).join(" · ");
        badge.dataset.state = conflict || (mode !== false && connected === false) || lastWrite === "Save failed" ? "error" :
            pending ? "pending" : connected ? "ready" : "";
    }
}

// Serialize requests within this browser. The host also checks its revision on every PUT.
let tail = Promise.resolve();
function serialized(task) {
    const invoke = () => navigator.locks
        ? navigator.locks.request("dnd-character-sheet:inventory", task)
        : task();
    const result = tail.then(invoke, invoke);
    tail = result.catch(() => {});
    return result;
}

const draftKey = "sheet-recovery-v1";
let cache;
let conflict = false;
let lastPoll;
let dirty = false;
const watchers = new Map();
export function watch(id, callback) { watchers.set(id, callback); }
export function unwatch(id) { watchers.delete(id); }

async function notifyViews() {
    if (!dirty || pending || document.hidden) return;
    dirty = false;
    for (const watcher of [...watchers.values()]) {
        try { if (!await watcher.invokeMethodAsync("RefreshRepository")) dirty = true; }
        catch { dirty = true; }
    }
}

function hasDraft() { return !!localStorage.getItem(draftKey); }
function difference(left, right) {
    return [...new Set([...Object.keys(left), ...Object.keys(right)])].filter(k => left[k] !== right[k]);
}
// A failed replay can leave the last network snapshot behind the edits on
// this device. Include the draft even in a second tab with an older cache.
function offlineSnapshot(snapshot) {
    const records = { ...snapshot.records };
    for (const [key, change] of Object.entries(JSON.parse(localStorage.getItem(draftKey) || "{}"))) {
        if (change.after === null) delete records[key];
        else records[key] = change.after;
    }
    return { records };
}

function remember(before, after) {
    const prior = JSON.parse(localStorage.getItem(draftKey) || "{}");
    for (const key of difference(before, after)) {
        const original = prior[key] ? prior[key].before : before[key] ?? null;
        prior[key] = { before: original, after: after[key] ?? null };
    }
    localStorage.setItem(draftKey, JSON.stringify(prior));
    cache = { records: after };
    connected = false;
}

async function put(snapshot, records) {
    const response = await fetch(endpoint, {
        method: "PUT", signal: AbortSignal.timeout(12000),
        headers: { "Content-Type": "application/json", "X-DnD-Repository": "1", "If-Match": snapshot.revision },
        body: JSON.stringify(records)
    });
    if ([502, 503, 504].includes(response.status)) throw new TypeError("Host temporarily unavailable.");
    if (response.status === 412) return false;
    if (!response.ok) throw new Error("Could not save the shared repository.");
    return true;
}

// Replay only when all touched records still match. A lost PUT response may mean
// the host already saved the transaction, so treat an exact match as success.
async function recover(snapshot) {
    const raw = localStorage.getItem(draftKey);
    if (!raw) { conflict = false; return snapshot; }
    const draft = Object.entries(JSON.parse(raw));
    const matches = field => draft.every(([key, value]) => (snapshot.records[key] ?? null) === value[field]);
    if (!matches("after")) {
        if (!matches("before")) { conflict = true; return snapshot; }
        const merged = { ...snapshot.records };
        for (const [key, value] of draft) {
            if (value.after === null) delete merged[key];
            else merged[key] = value.after;
        }
        if (!await put(snapshot, merged)) throw new Error("Host changed, retrying.");
        // The recovery PUT consumed the old revision. A write that triggered
        // recovery must use a fresh ETag, even if another player just saved.
        snapshot = await repository();
        if (!snapshot) throw new Error("Could not refresh after recovery.");
    }
    if (localStorage.getItem(draftKey) === raw) localStorage.removeItem(draftKey);
    conflict = false;
    dirty = true;
    lastWrite = "Saved";
    return snapshot;
}

// A timed-out poll can take longer than the interval. Never queue another
// poll behind it or re-enter a sheet while it is still refreshing.
let polling = false;
async function checkConnection() {
    if (document.hidden || pending || polling) return;
    polling = true;
    try { await pollAndRefresh(); }
    finally { polling = false; }
}

async function pollAndRefresh() {
    try {
        if (mode !== false) await serialized(async () => {
            const latest = await repository(hasDraft() ? undefined : lastPoll);
            if (latest) {
                if (lastPoll && latest.revision !== lastPoll) dirty = true;
                mode = true;
                lastPoll = latest.revision;
                cache = await recover(latest);
                lastPoll = cache.revision;
            } else if (!lastPoll && !hasDraft()) mode = false;
            connected = true;
        });
    } catch { connected = false; }
    renderStatus();
    await notifyViews();
}

if (typeof customElements !== "undefined" && !customElements.get("save-status")) {
    customElements.define("save-status", class extends HTMLElement {
        connectedCallback() { renderStatus(); }
    });
    customElements.define("sync-recovery", class extends HTMLElement {
        connectedCallback() {
            this.innerHTML = '<span></span> <button class="btn btn-sm btn-outline-secondary">Retry</button> <button class="btn btn-sm btn-outline-secondary">Download pending changes</button> <button class="btn btn-sm btn-outline-danger">Use host version</button>';
            const [retry, download, discard] = this.querySelectorAll("button");
            retry.onclick = checkConnection;
            download.onclick = () => {
                const patch = JSON.parse(localStorage.getItem(draftKey) || "{}");
                const records = {};
                for (const [key, value] of Object.entries(patch))
                    if (!key.startsWith("dnd-character-sheet:history:") && (value.after ?? value.before))
                        records[key] = JSON.parse(value.after ?? value.before);
                downloadBackupFile("pending-recovery.json", records);
            };
            discard.onclick = async () => {
                if (!confirm("Discard pending changes on this device and reload the host version?")) return;
                try {
                    await serialized(async () => {
                        if (!await repository()) throw new Error();
                        localStorage.removeItem(draftKey);
                    });
                    location.reload();
                } catch { alert("Host unavailable. Your pending changes are still here."); }
            };
            renderStatus();
        }
    });
    document.addEventListener("visibilitychange", checkConnection);
    window.addEventListener("online", checkConnection);
    window.addEventListener("offline", checkConnection);
    window.addEventListener("storage", event => {
        if (event.key === draftKey || event.key?.startsWith("dnd-character-sheet:")) dirty = true;
    });
    setInterval(checkConnection, 6000);
    checkConnection();
}

async function run(operation, args, writes) {
    if (writes) { pending++; renderStatus(); }
    try {
        const result = await serialized(() => transact(operation, args, writes));
        if (writes) lastWrite = result === null || result === false ? "Save failed" : "Saved";
        return result;
    } catch (error) {
        if (writes) lastWrite = "Save failed";
        throw error;
    } finally {
        if (writes) pending--;
        renderStatus();
    }
}

function localCommit(before, after) {
    const changed = difference(before, after);
    const applied = [];
    try {
        for (const key of changed) {
            if (after[key] === undefined) localStorage.removeItem(key);
            else localStorage.setItem(key, after[key]);
            applied.push(key);
        }
    } catch (error) {
        for (const key of applied.reverse()) {
            if (before[key] === undefined) localStorage.removeItem(key);
            else localStorage.setItem(key, before[key]);
        }
        throw error;
    }
}

async function transact(operation, args, writes) {
    // Stagger simultaneous party writes. Every retry re-checks the original
    // character/inventory snapshot before updating the repository.
    const deadline = Date.now() + 12000;
    for (let attempt = 0; attempt === 0 || Date.now() < deadline; attempt++) {
        if (attempt) {
            const delay = Math.min(400, 20 * 2 ** (attempt - 1));
            await new Promise(resolve => setTimeout(resolve, delay * (0.5 + Math.random())));
        }
        let snapshot;
        if (mode !== false) {
            try {
                snapshot = await repository(cache?.revision);
                if (!snapshot && cache?.revision) snapshot = cache;
                if (!snapshot && hasDraft()) throw new Error("Pending shared save.");
                mode = !!snapshot;
                if (snapshot) {
                    connected = true;
                    lastPoll ??= snapshot.revision;
                    cache = snapshot = await recover(snapshot);
                }
            } catch (error) {
                connected = false;
                if (!(snapshot || cache) || mode !== true || !(error instanceof TypeError || error.name === "TimeoutError")) throw error;
                cache = snapshot = offlineSnapshot(snapshot ?? cache);
            }
        }
        if (conflict && writes) throw new Error("Resolve the pending save conflict first.");
        const before = snapshot?.records ?? Object.fromEntries(Object.entries(localStorage)
            .filter(([key]) => key.startsWith("dnd-character-sheet:")));
        const after = { ...before };
        let result;
        if (operation === restoreVersion && snapshot && !connected)
            throw new Error("Reconnect before restoring a version.");
        if (operation === restoreVersion || operation === summaries) result = await operation(after, ...args);
        else {
            const previous = storage;
            storage = {
                keys: () => Object.keys(after),
                getItem: key => after[key] ?? null,
                setItem: (key, value) => after[key] = String(value),
                removeItem: key => delete after[key]
            };
            try { result = operation(...args); }
            finally { storage = previous; }
        }
        if (!writes || !difference(before, after).length) return result;
        await snapshotChanges(before, after, operation.name);
        if (!snapshot) {
            localCommit(before, after);
            return result;
        }
        if (!connected) { remember(before, after); return result; }
        try {
            if (!await put(snapshot, after)) {
                cache = undefined;
                continue;
            }
            cache = { records: after };
            return result;
        } catch (error) {
            if (!(error instanceof TypeError || error.name === "TimeoutError")) throw error;
            remember(before, after);
            return result;
        }
    }
    throw new Error("The shared repository is busy. Try again.");
}

export const historyList = key => run(summaries, [key], false);
export const restoreCharacter = (...args) => run(restoreVersion, args, true);

function storageKeys() {
    return storage === window.localStorage ? Object.keys(storage) : storage.keys();
}

function writeLocal(key, value) {
    storage.setItem(key, value);
}

function readLocal(key) {
    return storage.getItem(key);
}

function listLocal(prefix) {
    const records = [];
    for (const key of storageKeys()) {
        if (!key.startsWith(prefix)) continue;
        const value = storage.getItem(key);
        if (value !== null) records.push([key, value]);
    }
    return records;
}

function tryWriteNewLocal(key, value) {
    if (storage.getItem(key) !== null) return false;
    storage.setItem(key, value);
    return true;
}

function removeLocal(key) {
    return storage.removeItem(key);
}

function readCharacter(key) {
    const value = storage.getItem(key);
    if (value === null) throw new Error("This character is no longer saved.");
    return JSON.parse(value);
}

function renameCharacterLocal(key, name, savedAt) {
    const character = readCharacter(key);
    character.Sheet.Name = name;
    character.SavedAt = savedAt;
    writeLocal(key, JSON.stringify(character));
}

function sameWallet(left, right) {
    return left.Gold === right.Gold && ["Copper", "Silver", "Gold", "Platinum"]
        .every(coin => left.Coins?.[coin] === right.Coins?.[coin]);
}

function updateCharacterLocal(key, value, previousSheet, savedAt) {
    return updateSavedCharacter(key, value, previousSheet, savedAt);
}

// Date.parse truncates .NET timestamps to milliseconds. Compare the remaining
// four ticks too, allowing the serializer to trim trailing fractional zeros.
function sameRevision(left, right) {
    const ticks = value => (/\.(\d+)/.exec(value)?.[1] ?? "").padEnd(7, "0").slice(3, 7);
    return Date.parse(left) === Date.parse(right) && ticks(left) === ticks(right);
}

function updateSavedCharacter(key, value, previousSheet, savedAt) {
    const current = readCharacter(key);
    if (!sameRevision(current.SavedAt, savedAt)) return null;
    let character = JSON.parse(value);
    const original = JSON.parse(previousSheet);
    if (JSON.stringify(original.AbilityBoons ?? []) !== JSON.stringify(current.Sheet.AbilityBoons ?? []) ||
        JSON.stringify(original.Scores) !== JSON.stringify(current.Sheet.Scores) ||
        original.CharacterLevel !== current.Sheet.CharacterLevel) return null;
    const previousFavorites = JSON.stringify(original.FavoriteSpells ?? []);
    if (previousFavorites !== JSON.stringify(character.Sheet.FavoriteSpells ?? [])) {
        if (previousFavorites !== JSON.stringify(current.Sheet.FavoriteSpells ?? [])) return null;
        current.Sheet.FavoriteSpells = character.Sheet.FavoriteSpells;
        current.SavedAt = character.SavedAt;
        const updated = JSON.stringify(current);
        writeLocal(key, updated);
        return updated;
    }
    character.Sheet.FavoriteSpells = current.Sheet.FavoriteSpells ?? null;
    const previousStrongholds = JSON.stringify(original.Strongholds ?? []);
    const strongholdsChanged = previousStrongholds !== JSON.stringify(character.Sheet.Strongholds ?? []);
    if (previousStrongholds !== JSON.stringify(current.Sheet.Strongholds ?? [])) return null;
    const previous = original.Equipment;
    const storedEquipment = current.Sheet.Equipment;
    const updatedEquipment = character.Sheet.Equipment;
    const walletChanged = !sameWallet(previous, updatedEquipment);
    if (strongholdsChanged) {
        if (walletChanged) {
            if (!sameWallet(previous, storedEquipment)) return null;
            storedEquipment.Coins = updatedEquipment.Coins;
            storedEquipment.Gold = updatedEquipment.Gold;
        }
        current.Sheet.Strongholds = character.Sheet.Strongholds;
        current.SavedAt = character.SavedAt;
        const updated = JSON.stringify(current);
        writeLocal(key, updated);
        return updated;
    }
    const previousItems = JSON.stringify(previous.Items);
    const sameItems = previousItems === JSON.stringify(storedEquipment.Items);
    const sameDefinitions = JSON.stringify(previous.Definitions ?? {}) === JSON.stringify(storedEquipment.Definitions ?? {});
    const walletOnly = walletChanged && previousItems === JSON.stringify(updatedEquipment.Items);
    const sameTransfer = (previous.TransferRevision ?? null) === (storedEquipment.TransferRevision ?? null);
    if (!walletOnly && (!sameItems || !sameDefinitions || !sameTransfer)) return null;

    if (walletChanged) {
        if (!sameWallet(previous, storedEquipment)) return null;
        if (walletOnly) {
            storedEquipment.Coins = updatedEquipment.Coins;
            storedEquipment.Gold = updatedEquipment.Gold;
            current.SavedAt = character.SavedAt;
            character = current;
        }
    } else {
        updatedEquipment.Coins = storedEquipment.Coins ?? null;
        updatedEquipment.Gold = storedEquipment.Gold;
    }

    if ((character.Sheet.Party ?? "") !== (current.Sheet.Party ?? "")) delete character.PendingSave;
    character.Sheet.Name = current.Sheet.Name;
    const updated = JSON.stringify(character);
    writeLocal(key, updated);
    return updated;
}

// Run inside the same retryable transaction as other party edits. If another
// device created the room first, return its id without changing any loot.
function journalRoomLocal(key, emptyGroup, proposed) {
    const group = JSON.parse(storage.getItem(key) ?? emptyGroup);
    if (group.JournalId) return group.JournalId;
    if (mode === true && (!connected || hasDraft())) throw new Error("Reconnect before creating a journal.");
    group.JournalId = proposed;
    storage.setItem(key, JSON.stringify(group));
    return proposed;
}
export const journalRoom = (...args) => run(journalRoomLocal, args, true);

function tryReplaceLocal(key, expected, value) {
    if (storage.getItem(key) !== expected) return false;
    writeLocal(key, value);
    return true;
}

function tryTransferInventoryLocal(characterKey, oldCharacter, newCharacter, groupKey, oldGroup, newGroup, toGroup) {
    if (storage.getItem(characterKey) !== oldCharacter || storage.getItem(groupKey) !== oldGroup)
        return false;

    const [sourceKey, previousSource, updatedSource, targetKey, updatedTarget] = toGroup
        ? [characterKey, oldCharacter, newCharacter, groupKey, newGroup]
        : [groupKey, oldGroup, newGroup, characterKey, newCharacter];

    writeLocal(sourceKey, updatedSource);
    try {
        writeLocal(targetKey, updatedTarget);
    } catch (error) {
        // Restore the source if the destination write fails, for example when browser storage is full.
        if (previousSource === null) storage.removeItem(sourceKey);
        else writeLocal(sourceKey, previousSource);
        throw error;
    }
    return true;
}

function tryPurchaseInventoryLocal(characterKey, oldCharacter, newCharacter, groupKey, oldGroup, newGroup) {
    if (storage.getItem(characterKey) !== oldCharacter || storage.getItem(groupKey) !== oldGroup)
        return false;

    if (newCharacter !== null) writeLocal(characterKey, newCharacter);
    try {
        if (newGroup !== null) writeLocal(groupKey, newGroup);
    } catch (error) {
        if (newCharacter !== null) writeLocal(characterKey, oldCharacter);
        throw error;
    }
    return true;
}

function downloadBackupLocal(filename, characterPrefix, spellPrefix, groupKey) {
    const keys = [...storageKeys()].filter(key =>
        key.startsWith(characterPrefix) || key.startsWith(spellPrefix) || (key === groupKey || key.startsWith(groupKey + ":")));
    const records = Object.fromEntries(keys.map(key => [key, JSON.parse(storage.getItem(key))]));
    downloadBackupFile(filename, records);
}

function downloadCharacterBackupLocal(characterKey, spellPrefix) {
    const raw = storage.getItem(characterKey);
    if (raw === null) throw new Error("The character is no longer in this browser.");
    const character = JSON.parse(raw);
    const sheet = character.Sheet;
    const magic = sheet.Magic;
    const spellNames = [
        ...[magic.Cantrips, magic.Spellbook, magic.Prepared, magic.Known].flatMap(list => (list ?? []).map(spell => spell.Name)),
        ...(magic.AlwaysPrepared ?? []), ...(magic.GrantedSpells ?? []), ...(sheet.FavoriteSpells ?? []),
        ...(character.Play?.Effects ?? []).map(effect => effect.Name)
    ];
    const records = { [characterKey]: character };
    for (const name of new Set(spellNames.filter(name => typeof name === "string").map(name => name.toUpperCase()))) {
        const key = spellPrefix + name;
        const spell = storage.getItem(key);
        if (spell !== null) records[key] = JSON.parse(spell);
    }
    const filename = sheet.Name.trim().replace(/[<>:"/\\|?*\x00-\x1f]/g, "-").slice(0, 80) || "unnamed";
    downloadBackupFile("character-" + filename + ".json", records);
}

function downloadBackupFile(filename, records) {
    const url = URL.createObjectURL(new Blob([JSON.stringify({
        format: "dnd-character-sheet-backup-v1",
        records
    }, null, 2)], { type: "application/json" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = filename;
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
}

function partyRecordsLocal(characterPrefix, groupKey) {
    return [...listLocal(characterPrefix), ...listLocal(groupKey).filter(([key]) =>
        key === groupKey || key.startsWith(groupKey + ":"))];
}

function applyPartyChangeLocal(characterPrefix, groupKey, expected, updates, removals) {
    const current = new Map(partyRecordsLocal(characterPrefix, groupKey));
    if (current.size !== expected.length || expected.some(([key, raw]) => current.get(key) !== raw))
        return false;
    try {
        for (const [key, raw] of updates) writeLocal(key, raw);
    } catch (error) {
        for (const [key] of updates) {
            if (current.has(key)) writeLocal(key, current.get(key));
            else removeLocal(key);
        }
        throw error;
    }
    for (const key of removals) removeLocal(key);
    return true;
}

function downloadPartyBackupLocal(key, name, empty) {
    const filename = name.trim().replace(/[<>:"/\\|?*\x00-\x1f]/g, "-").slice(0, 80) || "unnamed";
    downloadBackupFile("party-" + filename + ".json", { [key]: JSON.parse(storage.getItem(key) ?? empty) });
}

function restoreBackupLocal(records) {
    const added = [];
    try {
        for (const [key, value] of Object.entries(records)) {
            if (tryWriteNewLocal(key, value)) added.push(key);
        }
        return added.length;
    } catch (error) {
        for (const key of added) storage.removeItem(key);
        throw error;
    }
}

export async function localSaveCount() {
    if (location.hostname !== "127.0.0.1" || mode !== true) return 0;
    return browserRecords().length;
}

function browserRecords() {
    return Object.entries(window.localStorage)
        .filter(([key]) => /^dnd-character-sheet:(character:|custom-spell:|group-inventory(?:$|:))/.test(key));
}

export async function copyBrowserSaves() {
    if (location.hostname !== "127.0.0.1" || !(await repository())) return 0;
    return run(restoreBackupLocal, [Object.fromEntries(browserRecords())], true);
}

export const write = (...args) => run(writeLocal, args, true);

export const read = (...args) => run(readLocal, args, false);

export const list = (...args) => run(listLocal, args, false);

export const tryWriteNew = (...args) => run(tryWriteNewLocal, args, true);

export const remove = (...args) => run(removeLocal, args, true);

export const renameCharacter = (...args) => run(renameCharacterLocal, args, true);

export const updateCharacter = (...args) => run(updateCharacterLocal, args, true);

export const tryReplace = (...args) => run(tryReplaceLocal, args, true);

export const tryTransferInventory = (...args) => run(tryTransferInventoryLocal, args, true);

export const tryPurchaseInventory = (...args) => run(tryPurchaseInventoryLocal, args, true);

export const downloadBackup = (...args) => run(downloadBackupLocal, args, false);

export const downloadCharacterBackup = (...args) => run(downloadCharacterBackupLocal, args, false);

export const partyRecords = (...args) => run(partyRecordsLocal, args, false);

export const applyPartyChange = (...args) => run(applyPartyChangeLocal, args, true);

export const downloadPartyBackup = (...args) => run(downloadPartyBackupLocal, args, false);

export const restoreBackup = (...args) => run(restoreBackupLocal, args, true);
