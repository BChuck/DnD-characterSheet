export async function printCharacter() {
    await document.fonts.ready;
    window.print();
}
