// A tab gets a fresh lease on every sheet mount. LAN HTTP does not always support randomUUID.
const empty = "00000000-0000-0000-0000-000000000000";
export function watch(id, receiver) {
    const tab = Array.from(crypto.getRandomValues(new Uint8Array(16)), b => b.toString(16).padStart(2, "0")).join("");
    const key = "table-presence:" + tab;
    let stopped = false, local = false, timer, previous;
    const send = sheet => fetch("/__presence", {
        method: "POST", cache: "no-store", keepalive: sheet === empty,
        headers: { "X-Table-Tab": tab, "X-Table-Sheet": sheet },
        signal: AbortSignal.timeout(5000)
    });
    // Development server fallback for sheets in tabs of the same browser.
    function localSheets() {
        localStorage.setItem(key, id + "," + Date.now());
        const ids = [];
        for (const name of Object.keys(localStorage).filter(n => n.startsWith("table-presence:"))) {
            const [sheet, stamp] = (localStorage.getItem(name) || "").split(",");
            if (Date.now() - Number(stamp) < 16000) ids.push(sheet);
            else localStorage.removeItem(name);
        }
        return ids;
    }
    async function tick() {
        let ids = null;
        try {
            if (!local) {
                const response = await send(id);
                const text = await response.text();
                if (response.ok && text.startsWith("online:")) ids = text.slice(7).split(",").filter(Boolean);
                else if ([404, 405].includes(response.status) || response.headers.get("content-type")?.includes("text/html")) local = true;
            }
            if (stopped) return;
            if (local) ids = localSheets();
        } catch { /* Unknown connectivity is different from an offline party. */ }
        if (stopped) return;
        const current = JSON.stringify(ids?.sort() ?? null);
        if (previous !== current) {
            try { await receiver.invokeMethodAsync("PresenceChanged", ids); previous = current; }
            catch { /* Retry on the next heartbeat unless this sheet was closed. */ }
        }
        if (!stopped) timer = setTimeout(tick, 4000);
    }
    function leave() {
        if (local) localStorage.removeItem(key);
        else send(empty).catch(() => {});
    }
    addEventListener("pagehide", leave);
    tick();
    return { stop() {
        stopped = true;
        clearTimeout(timer);
        removeEventListener("pagehide", leave);
        leave();
    }};
}
