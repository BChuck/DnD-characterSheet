// Apply preferences before the first paint. They belong to this browser, not the save.
window.sheetDisplay = (() => {
    const key = "sheet-display-v1";
    const root = document.documentElement;
    function apply(settings) {
        root.dataset.bsTheme = settings.dark ? "dark" : "light";
        root.dataset.density = settings.compact ? "compact" : "comfortable";
        root.style.fontSize = [90,100,110,125,150].includes(settings.size) ? settings.size + "%" : "100%";
    }
    let current = {};
    try { current = JSON.parse(localStorage.getItem(key)) || {}; } catch { }
    apply(current);
    return {
        get: () => current,
        set(settings) {
            current = settings;
            apply(current);
            try { localStorage.setItem(key, JSON.stringify(current)); return true; }
            catch { return false; }
        }
    };
})();
