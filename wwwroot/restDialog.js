export function show(dialog) {
    if (!dialog?.isConnected || dialog.open) return;
    dialog.addEventListener("cancel", event => {
        event.preventDefault();
        dialog.querySelector("[data-rest-done]")?.click();
    });
    dialog.showModal();
}

export function close(dialog) {
    if (dialog?.open) dialog.close();
}
