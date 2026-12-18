// Keep native disclosure behavior. Remember layout on this device for saved sheets only.
customElements.define("sheet-memory", class extends HTMLElement {
    connectedCallback() {
        queueMicrotask(() => {
            if (!this.isConnected) return;
            const id = this.closest("[data-sheet-id]")?.dataset.sheetId;
            const section = this.closest("details");
            if (!id || !section) return;
            const key = "sheet-layout:" + id + ":" + this.textContent;
            try {
                const value = localStorage.getItem(key);
                if (value !== null) section.open = value === "open";
            } catch { /* Layout preferences are optional. */ }
            this.remember = () => {
                try { localStorage.setItem(key, section.open ? "open" : "closed"); }
                catch { /* Continue even when storage is disabled. */ }
            };
            this.section = section;
            section.addEventListener("toggle", this.remember);
        });
    }
    disconnectedCallback() { this.section?.removeEventListener("toggle", this.remember); }
});

// A sticky selector's bounding box stays at the top even when the first row
// is thousands of pixels away. Use the in-flow tabs or the content below them.
function scrollToCharacterView() {
    const tabs = document.querySelector(".character-views");
    if (!tabs) return;
    let target = tabs;
    if (!tabs.offsetHeight) {
        target = tabs.nextElementSibling;
        while (target && !target.offsetHeight) target = target.nextElementSibling;
    }
    if (!target) return;
    const mobile = document.querySelector(".mobile-views");
    window.scrollBy({top: target.getBoundingClientRect().top - mobile.offsetHeight - 6, behavior:"instant"});
}

document.addEventListener("change", event => {
    if (event.isTrusted && event.target.matches(".mobile-views select"))
        requestAnimationFrame(scrollToCharacterView);
});

// Close through the component's own button so its trigger also resets aria-expanded.
window.sheetInfo = {
    open(panel) {
        if (!panel?.isConnected) return;
        for (const other of document.querySelectorAll("aside.wizard-info")) {
            if (other !== panel) other.querySelector(".btn-close")?.click();
        }
        if (!panel.closest("dialog, .modal") && !panel.matches(
            ".wizard-with-info > aside, .spell-tab-layout > aside, .level-up-layout > aside"))
            panel.dataset.dock = "right";
        panel.scrollTop = 0;
    }
};
document.addEventListener("keydown", event => {
    if (event.key !== "Escape" || document.querySelector("dialog[open]")) return;
    const panel = document.querySelector("aside.wizard-info");
    if (!panel?.getClientRects().length) return;
    const trigger = document.querySelector('[aria-controls="' + CSS.escape(panel.id) + '"]');
    panel.querySelector(".btn-close")?.click();
    trigger?.focus({preventScroll: true});
});

document.addEventListener("change", event => {
    const select = event.target;
    if (!select.matches(".jump-to") || !select.value) return;
    const key = select.value;
    select.selectedIndex = 0;
    jumpToSection(select.closest(".character-sheet"), key);
});

document.addEventListener("click", event => {
    const button = event.target.closest("[data-show-reminders]");
    if (button) jumpToSection(button.closest(".character-sheet"), "reminders");
});

function jumpToSection(sheet, key) {
    const target = sheet.querySelector('[data-jump="' + CSS.escape(key) + '"]');
    if (!target) return;
    if (target.matches("details")) target.open = true;
    const bar = sheet.querySelector(".vitals");
    const offset = parseFloat(getComputedStyle(bar).top) + bar.offsetHeight + 12;
    window.scrollBy(0, target.getBoundingClientRect().top - offset);
    const focus = target.querySelector(":scope > summary") ?? target;
    if (focus === target) focus.tabIndex = -1;
    focus.focus({preventScroll:true});
}

window.focusCombatSheet = sheet => {
    requestAnimationFrame(() => {
        if (sheet?.getClientRects().length) sheet.scrollIntoView({block: "start", behavior: "instant"});
    });
};
