// Decode locally and save only a small square thumbnail, without the original metadata.
window.characterPortrait = async input => {
    const file = input.files[0];
    input.value = "";
    if (!file || file.size > 10 * 1024 * 1024 || !["image/png", "image/jpeg", "image/webp"].includes(file.type)) return null;
    const image = new Image();
    const url = URL.createObjectURL(file);
    try {
        image.src = url;
        await image.decode();
        const canvas = document.createElement("canvas");
        canvas.width = canvas.height = 256;
        const context = canvas.getContext("2d");
        context.fillStyle = "#fffaf2";
        context.fillRect(0, 0, 256, 256);
        const size = Math.min(image.naturalWidth, image.naturalHeight);
        context.drawImage(image, (image.naturalWidth-size)/2, (image.naturalHeight-size)/2, size, size, 0, 0, 256, 256);
        return canvas.toDataURL("image/jpeg", .82);
    } catch { return null; }
    finally { URL.revokeObjectURL(url); }
};
