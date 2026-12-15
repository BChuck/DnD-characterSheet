window.watchInventoryClickAway = function (list, receiver) {
    if (!list?.isConnected) return { dispose() {} };
    const onClick = event => {
        const selected = list.querySelector(".gear-open");
        if (!selected || selected.contains(event.target)) return;
        if (list.contains(event.target) && event.target.closest?.(".gear-item-name")) return;
        receiver.invokeMethodAsync("ClearItemSelection", selected.dataset.itemName)
            .catch(error => {
                if (list.isConnected) console.error("Could not clear the inventory selection.", error);
            });
    };
    document.addEventListener("click", onClick, true);
    return { dispose: () => document.removeEventListener("click", onClick, true) };
};
