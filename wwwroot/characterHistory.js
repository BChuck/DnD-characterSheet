// History is stored separately so it never becomes part of the next character snapshot.
export const characterPrefix = "dnd-character-sheet:character:";
export const historyPrefix = "dnd-character-sheet:history:";
const groupPrefix = "dnd-character-sheet:group-inventory";
const historyKey = key => historyPrefix + key.slice(characterPrefix.length);
const versions = (records, key) => JSON.parse(records[historyKey(key)] || "[]");

async function pack(value) {
    const text = JSON.stringify(value);
    if (!globalThis.CompressionStream) return text;
    const stream = new Blob([text]).stream().pipeThrough(new CompressionStream("gzip"));
    const bytes = new Uint8Array(await new Response(stream).arrayBuffer());
    let binary = "";
    for (let i = 0; i < bytes.length; i += 8192)
        binary += String.fromCharCode(...bytes.subarray(i, i + 8192));
    return "gz:" + btoa(binary);
}

async function unpack(data) {
    if (!data.startsWith("gz:")) return JSON.parse(data);
    const bytes = Uint8Array.from(atob(data.slice(3)), c => c.charCodeAt(0));
    const stream = new Blob([bytes]).stream().pipeThrough(new DecompressionStream("gzip"));
    return JSON.parse(await new Response(stream).text());
}

function describe(before, after, operation, linked) {
    if (!after) return "Deleted character";
    if (operation === "restoreVersion") return "Restored a version";
    if (linked) return "Shared inventory change";
    if (after.Sheet.CharacterLevel !== before.Sheet.CharacterLevel) return "Level change";
    if (after.Sheet.Name !== before.Sheet.Name) return "Renamed character";
    if (after.RecentActivity?.[0]?.At !== before.RecentActivity?.[0]?.At)
        return after.RecentActivity?.[0]?.Message?.slice(0, 160) || "Play action";
    for (const [key, label] of Object.entries({Notes:"Play notes", Portrait:"Portrait", Gear:"Gear",
        SharePartyStatus:"Party sharing", PinnedFeatures:"Pinned features"}))
        if (JSON.stringify(before[key]) !== JSON.stringify(after[key])) return label;
    if (JSON.stringify(before.Sheet.Equipment) !== JSON.stringify(after.Sheet.Equipment)) return "Inventory";
    return "Character update";
}

export async function snapshotChanges(before, after, operation) {
    const changed = [...new Set([...Object.keys(before), ...Object.keys(after)])].filter(k => before[k] !== after[k]);
    const groups = changed.filter(k => k.startsWith(groupPrefix));
    for (const key of changed.filter(k => k.startsWith(characterPrefix))) {
        if (!before[key]) {
            // A new import reusing a deleted ID starts its own chain.
            if (operation !== "restoreVersion") delete after[historyKey(key)];
            continue;
        }
        const old = JSON.parse(before[key]);
        const current = JSON.parse(after[key] || "null");
        const barrier = operation === "applyPartyChangeLocal" || groups.length > 1 ||
            (current && (current.Sheet.Party ?? "") !== (old.Sheet.Party ?? ""));
        const linked = groups.length === 1 && !barrier;
        const group = groups[0];
        const entry = {
            id: Array.from(crypto.getRandomValues(new Uint32Array(4))).join("-"),
            at: new Date().toISOString(), name: old.Sheet.Name, level: old.Sheet.CharacterLevel,
            label: describe(old, current, operation, linked), barrier: !!barrier, linked,
            deleted: !current, expected: current?.SavedAt,
            data: await pack({character: before[key], ...(linked ? {
                group, previous: before[group] ?? null, expected: after[group] ?? null
            } : {})})
        };
        const list = [entry, ...versions(before, key)].slice(0, 20);
        while (list.length > 1 && JSON.stringify(list).length > 500000) list.pop();
        after[historyKey(key)] = JSON.stringify(list);
    }
}

export function summaries(records, key) {
    const keys = key ? [key] : Object.keys(records).filter(k => k.startsWith(historyPrefix))
        .map(k => characterPrefix + k.slice(historyPrefix.length)).filter(k => !records[k]);
    return keys.flatMap(k => {
        let blocked = false;
        return versions(records,k).slice(0,key ? 20 : 1).map(({data, ...entry}) => {
            const locked = blocked || entry.barrier;
            blocked ||= entry.barrier || entry.linked;
            return {...entry, key:k, locked};
        });
    });
}

export async function restoreVersion(records, key, id, head) {
    const list = versions(records,key);
    const entry = list.find(v => v.id === id);
    if (!entry || list[0].id !== head || summaries(records,key).find(v=>v.id===id).locked)
        throw new Error("History changed or the restore crosses a party transaction. Refresh and review.");
    const current = JSON.parse(records[key] || "null");
    if (list[0].deleted ? current !== null : current?.SavedAt !== list[0].expected)
        throw new Error("This character changed. Refresh before restoring.");
    const value = await unpack(entry.data);
    const restored = JSON.parse(value.character);
    if (key !== characterPrefix + restored.Id) throw new Error("Invalid character version.");
    if (entry.linked) {
        if (!value.group.startsWith(groupPrefix) || (records[value.group] ?? null) !== value.expected)
            throw new Error("Party loot has changed. This transfer cannot be reversed safely.");
        if (value.previous === null) delete records[value.group];
        else records[value.group] = value.previous;
    }
    restored.SavedAt = new Date().toISOString();
    records[key] = JSON.stringify(restored);
    if (!current) {
        const remaining = list.slice(1);
        if (remaining.length) remaining[0].expected = restored.SavedAt;
        records[historyKey(key)] = JSON.stringify(remaining);
    }
    return records[key];
}
