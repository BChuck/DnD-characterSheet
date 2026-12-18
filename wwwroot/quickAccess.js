// Reuse the live controls and validation. Only explicitly marked, non-spending
// actions may be invoked here. All other shortcuts just reveal and focus a section.
const one = selector => document.querySelector(selector);
const all = selector => Array.from(document.querySelectorAll(selector));
const label = node => node.textContent.replace(/\s+/g, " ").trim();
const page = "article.content ";
// The wizard retains earlier steps in hidden containers. Saved character tabs
// are different: those can be activated without discarding in-progress work.
const available = node => !node.closest("dialog,[hidden]:not([data-quick-view])");
const view = () => one(".mobile-views select");

// Keep the return link in this tab only. No stored character data or presence lease.
let lastSheet;
function rememberSheet() {
    const sheet = one(".saved-character");
    const id = sheet?.querySelector("[data-sheet-id]")?.dataset.sheetId;
    if (id && /^[0-9a-f-]{36}$/i.test(id))
        lastSheet = { path: "characters/" + id, name: sheet.dataset.characterName || "character" };
}
document.addEventListener("click", rememberSheet, true);
window.addEventListener("popstate", rememberSheet, true);

function switchView(key) {
    const select = view();
    if (select && select.value !== key) {
        select.value = key;
        select.dispatchEvent(new Event("change", { bubbles: true }));
    }
}

function reveal(node, activate = false) {
    if (!node?.isConnected) return;
    const parent = node.closest("[data-quick-view]");
    if (parent) switchView(parent.dataset.quickView);
    for (let el = node; el; el = el.parentElement) {
        if (el.matches("details")) el.open = true;
    }
    const picker = node.getAttribute("aria-controls") === "play-action-picker";
    if (activate && node.getAttribute("aria-expanded") !== "true" && !node.disabled) node.click();
    requestAnimationFrame(() => {
        if (one("dialog[open]")) return;
        const field = node.dataset.quickForm && document.getElementById(node.dataset.quickForm);
        const panel = node.dataset.quickOpen === "Level up" && one(".level-up-layout");
        const target = field || panel || (picker && one("#play-action-picker")) || node;
        if (!target.isConnected) return;
        const focus = target.matches("details") ? target.querySelector("summary") : target;
        if (focus && !focus.matches("input,select,button,a,summary,textarea,[tabindex]")) focus.tabIndex = -1;
        focus?.focus({ preventScroll: true });
        const offset = [".mobile-views", ".vitals"].reduce((height, selector) => {
            const bar = one(selector);
            return height + (bar && getComputedStyle(bar).position === "sticky" ? bar.offsetHeight : 0);
        }, 14);
        window.scrollBy({ top: target.getBoundingClientRect().top - offset, behavior: "instant" });
    });
}

function commands() {
    const list = [];
    const seen = new Set();
    function add(group, title, run, searchOnly = false) {
        const key = group + "/" + title;
        if (!title || seen.has(key)) return;
        seen.add(key);
        list.push({ group, title, run, searchOnly });
    }
    const jump = (group, node, title, hidden) => add(group, title, () => reveal(node), hidden);
    const sections = { combat:"Play controls", health:"Damage or healing", inventory:"Inventory",
        effects:"Status effects", gear:"Equipment", abilities:"Skills & saves", training:"Proficiencies",
        magic:"Magic", features:"Features & traits", reminders:"Reminders", resources:"Resources" };

    for (const node of all(page + '[data-quick-open], article.content [aria-controls="play-action-picker"]')) {
        if (!node.disabled && available(node)) {
            const title = node.dataset.quickOpen || label(node);
            add(node.closest(".dm") ? "On this page" : "Play", title, () => {
                if (title === (node.dataset.quickOpen || label(node))) reveal(node,true);
            });
        }
    }
    for (const node of all(page + "[data-quick]")) {
        if (!available(node)) continue;
        const hidden = node.closest("[data-quick-view][hidden]") && !node.closest("[data-quick-view=Sheet]");
        jump(node.matches(".enemy") ? "Enemies" : "On this page", node, node.dataset.quick, !!hidden);
    }
    if (view()) {
        for (const option of view().options) {
            add("Character", label(option), () => {
                switchView(option.value);
                requestAnimationFrame(scrollToCharacterView);
            });
        }
    }
    for (const node of all(page + "[data-jump]")) {
        if (!available(node)) continue;
        const key = node.dataset.jump;
        jump("Sheet", node, sections[key] || "Overview", ["overview","health","combat","training","magic"].includes(key));
    }
    for (const [selector, title] of [
        ["#saved-prepare-spells","Prepare spells"], [".wizard-navigation","Step controls"],
        [".level-up-layout","Level choices"], ["#store-type","Store filters"],
        [".journal-controls","Journal tools"], [".campaign-journal input[type=search]","Find a page"],
        [".campaign-journal .page-title","Current journal page"], ["#loot-recipient","Loot recipient"],
        ["#spell-favorite","Favorite spells"], ["#level-hp-roll","Rolled HP"],
        ["#level-notes","Level notes"], [".wizard-form .form-select","First choice"]
    ]) {
        const node = all(page + selector).find(available);
        if (node) jump("On this page", node, title);
    }
    if (!view() && lastSheet && (!one("[data-quick-character]") || one('[href="' + lastSheet.path + '"]'))) {
        const { path, name } = lastSheet;
        add("Navigate", "Return to " + name, () => {
            const anchor = document.createElement("a");
            anchor.href = path;
            document.body.append(anchor);
            anchor.click();
            anchor.remove();
        });
    }
    for (const link of all("#main-navigation a.nav-link")) {
        add("Navigate", label(link), () => {
            if (link.href === location.href) window.scrollTo(0,0);
            else link.click();
        });
    }
    add("Navigate","Rules reference", () => one(".rules-launch")?.click());
    add("Navigate","Back to top", () => window.scrollTo(0,0));

    // Index only rendered sections and safe targets. Avoid copying note contents.
    for (const link of all(page + "[data-quick-character]"))
        add("Open character",label(link),()=>link.click());
    for (const button of all(".journal-controls .import-word, .journal-controls .new-page, .journal-controls .export-page"))
        if (!button.disabled) add("Journal", label(button), () => button.click());
    for (const node of all(page + "[data-quick-form]")) {
        if (node.disabled || !available(node)) continue;
        const name = node.closest("[data-item-name]")?.dataset.itemName ?? node.closest("[data-loot-name]")?.dataset.lootName;
        add("Item actions", label(node) + " · " + name, () => reveal(node,true), true);
    }
    for (const node of all(page + ".gear-item-name"))
        add("Inventory", label(node), () => reveal(node, !node.closest(".gear-open")), true);
    for (const node of all(page + "[data-loot-name]"))
        jump("Party loot", node, node.dataset.lootName, true);
    for (const node of all(".spell-page a[aria-expanded], .wizard-form a[aria-expanded]"))
        if (available(node)) add("Spell details", label(node), () => reveal(node,true), true);
    for (const node of all(".wizard-form label[for], .level-up-layout label[for]")) {
        const field = node.control;
        if (field && !field.disabled && available(field) && label(node).length < 55)
            jump("Choices", field, label(node), true);
    }
    for (const node of all("article.content :is(h2,h3,h4,summary,legend)")) {
        if (node.closest("dialog,[contenteditable],.campaign-journal") || node.closest("[hidden]:not([data-quick-view])") ||
            node.matches("[data-quick]") || node.parentElement.matches("[data-quick],[data-jump]")) continue;
        const title = label(node);
        if (title.length > 65 || title.length < 3 || /^(math|details|more)$/i.test(title)) continue;
        const group = node.closest(".enemy");
        const secondary = !!view() || !!group || node.closest("[data-quick]") || node.closest("details:not([open]) details");
        jump("Sections", node, group ? group.dataset.quick + " · " + title : title, !!secondary);
    }
    const priority = ["On this page", "Play", "Character", "Navigate"];
    const rank = item => {
        if (item.group === "Play" || item.group === "Journal") return -1;
        if (item.group === "On this page" && view()) return 4;
        return priority.includes(item.group) ? priority.indexOf(item.group) : 5;
    };
    return list.sort((a,b) => rank(a) - rank(b));
}

function openQuick() {
    const dialog = one("#quick-access");
    if (!dialog || one("dialog[open]")) return;
    const input = dialog.querySelector("input");
    const results = dialog.querySelector(".quick-results");
    rememberSheet();
    const list = commands();
    input.placeholder = view() ? "Search actions, spells, items and sections" : "Find a destination or action";
    function render() {
        const words = input.value.trim().toLowerCase().split(/\s+/);
        results.replaceChildren();
        const groups = new Map();
        for (const item of list) {
            if (item.searchOnly && !words[0]) continue;
            const text = (item.group + " " + item.title).toLowerCase();
            if (!words.every(word => text.includes(word))) continue;
            if (!groups.has(item.group)) {
                const section = document.createElement("section");
                const heading = document.createElement("h3");
                heading.textContent = item.group;
                section.append(heading);
                groups.set(item.group,section);
                results.append(section);
            }
            const button = document.createElement("button");
            button.type = "button";
            button.textContent = item.title;
            button.onclick = () => { dialog.close(); item.run(); };
            groups.get(item.group).append(button);
        }
        if (!groups.size) results.textContent = "No matches. Try another name or action.";
        results.scrollTop = 0;
    }
    input.value = "";
    input.oninput = render;
    input.onkeydown = event => {
        if (event.key === "Enter" && !event.isComposing && input.value.trim() && results.querySelectorAll("button").length === 1) results.querySelector("button").click();
        if (event.key === "ArrowDown") results.querySelector("button")?.focus();
    };
    dialog.querySelector(".btn-close").onclick = () => dialog.close();
    dialog.onclose = () => {
        // A delayed close event may arrive after the menu has already reopened.
        if (dialog.open) return;
        results.replaceChildren();
        input.oninput = input.onkeydown = null;
    };
    render();
    dialog.showModal();
    if (matchMedia("(pointer: fine)").matches) input.focus();
    else dialog.querySelector(".btn-close").focus();
}

document.addEventListener("click", event => {
    if (event.target.closest("[data-open-quick]")) openQuick();
    const key = event.target.closest("[data-fast]")?.dataset.fast;
    if (key === "steps") reveal(all(".wizard-navigation").find(available));
    else if (key === "top") window.scrollTo(0,0);
    else if (key) reveal(one('[data-jump="' + key + '"],[data-fast-target="' + key + '"]'));
});
document.addEventListener("keydown", event => {
    if (event.defaultPrevented || event.repeat || event.isComposing || event.target.closest("[contenteditable=true]")) return;
    if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k" && one("#quick-access")) {
        event.preventDefault();
        if (one("#quick-access[open]")) one("#quick-access").close();
        else openQuick();
    }
});
