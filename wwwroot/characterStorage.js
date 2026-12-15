let storage = window.localStorage;
const endpoint = new URL("__repository", document.baseURI);
let mode;

async function repository() {
    const response = await fetch(endpoint, { cache: "no-store" });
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
    const action = pending ? "Saving…" : lastWrite;
    for (const badge of document.querySelectorAll("save-status")) {
        badge.textContent = [connection, action].filter(Boolean).join(" · ");
        badge.dataset.state = (mode !== false && connected === false) || lastWrite === "Save failed" ? "error" :
            pending ? "pending" : connected ? "ready" : "";
    }
}

async function checkConnection() {
    if (typeof document === "undefined" || document.hidden || mode === false || pending) return;
    try {
        if (mode === true) {
            // A sleeping tablet can lose its host. Probe the launcher without fetching every save.
            const response = await fetch(new URL("__portable", document.baseURI),
                { method: "HEAD", cache: "no-store", signal: AbortSignal.timeout(8000) });
            connected = response.ok;
        } else {
            mode = (await repository()) !== null;
            connected = mode;
        }
    } catch { connected = false; }
    renderStatus();
}

if (typeof customElements !== "undefined" && !customElements.get("save-status")) {
    customElements.define("save-status", class extends HTMLElement {
        connectedCallback() { renderStatus(); }
    });
    document.addEventListener("visibilitychange", checkConnection);
    window.addEventListener("online", checkConnection);
    window.addEventListener("offline", checkConnection);
    setInterval(checkConnection, 60000);
    checkConnection();
}

function checkAfterFailure() {
    // Let the pending count settle before distinguishing a write rejection from a lost host.
    setTimeout(checkConnection, 0);
}

async function run(operation, args, writes) {
    if (writes) { pending++; renderStatus(); }
    try {
        const result = await transact(operation, args, writes);
        connected = mode;
        if (writes) lastWrite = result === null || result === false ? "Save failed" : "Saved";
        return result;
    } catch (error) {
        if (writes) lastWrite = "Save failed";
        if (mode !== false) void checkAfterFailure();
        throw error;
    } finally {
        if (writes) pending--;
        renderStatus();
    }
}

async function transact(operation, args, writes) {
    let snapshot = mode === false ? null : await repository();
    mode = snapshot !== null;
    if (!snapshot) {
        const invoke = () => operation(...args);
        return writes && navigator.locks
            ? navigator.locks.request("dnd-character-sheet:inventory", invoke)
            : invoke();
    }

    for (let attempt = 0; attempt < 4; attempt++) {
        const entries = new Map(Object.entries(snapshot.records));
        const previous = storage;
        storage = {
            keys: () => entries.keys(),
            getItem: key => entries.get(key) ?? null,
            setItem: (key, value) => entries.set(key, String(value)),
            removeItem: key => entries.delete(key)
        };
        let result;
        try { result = operation(...args); }
        finally { storage = previous; }
        if (!writes || JSON.stringify(snapshot.records) === JSON.stringify(Object.fromEntries(entries))) return result;
        const response = await fetch(endpoint, {
            method: "PUT",
            headers: { "Content-Type": "application/json", "X-DnD-Repository": "1", "If-Match": snapshot.revision },
            body: JSON.stringify(Object.fromEntries(entries))
        });
        if (response.ok) return result;
        if (response.status !== 412) throw new Error("Could not save the shared repository.");
        snapshot = await repository();
    }
    throw new Error("The shared repository is busy. Try again.");
}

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

function updateSavedCharacter(key, value, previousSheet, savedAt) {
    const current = readCharacter(key);
    if (Date.parse(current.SavedAt) !== Date.parse(savedAt)) return null;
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

    character.Sheet.Name = current.Sheet.Name;
    const updated = JSON.stringify(character);
    writeLocal(key, updated);
    return updated;
}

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
    if (location.hostname !== "127.0.0.1" || !(await repository())) return 0;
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
