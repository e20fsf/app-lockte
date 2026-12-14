// Ctrl+D on a line of บันทึกผลผลิต presses its "คัดลอกบรรทัดบน" button (LineCarry, 14/12/2569) instead of the browser's bookmark.
document.addEventListener('keydown', function (e) {
    if (!(e.ctrlKey || e.metaKey) || e.shiftKey || e.altKey || (e.key !== 'd' && e.key !== 'D') || e.isComposing) return;
    var row = e.target instanceof Element ? e.target.closest('tr.prod-line') : null;
    if (!row) return;
    var button = row.querySelector('.copy-above');
    if (!button) return;
    e.preventDefault();
    // the field being typed in commits its text on blur; let that reach the server first, so the copy is not overwritten by it
    var field = e.target;
    if (typeof field.blur === 'function') field.blur();
    setTimeout(function () { button.click(); }, 0);
});
