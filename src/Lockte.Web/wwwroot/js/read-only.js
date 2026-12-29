// สิทธิ์ "ดูอย่างเดียว": while the layout carries #lk-read-only, grey the buttons that save or delete.
// Convenience only: the database refuses those saves whatever happens here.
(() => {
    const words = /^(✓\s*)?(บันทึก|ลบ|เพิ่ม|แก้|ยกเลิกใบ|ยกเลิกรายการ|ปิดงวด|เปิดงวด|คำนวณและบันทึก|สร้าง|นำเข้า|อนุมัติ|ตัด ?STOCK|ตัดสต็อก|โอน|ย้าย)/;
    const sweep = () => {
        if (!document.getElementById('lk-read-only')) {
            for (const button of document.querySelectorAll('.lk-ro-off')) {
                button.classList.remove('lk-ro-off');
                button.removeAttribute('aria-disabled');
                button.removeAttribute('tabindex');
            }
            return;
        }
        for (const button of document.querySelectorAll('.mud-main-content button, .mud-main-content a.mud-button-root, .mud-dialog button')) {
            const label = (button.textContent.trim() || button.getAttribute('aria-label') || button.title || '').trim();
            if (!words.test(label) || label.includes('พิมพ์') || button.classList.contains('lk-ro-off')) continue;
            button.classList.add('lk-ro-off');
            button.setAttribute('aria-disabled', 'true');
            button.tabIndex = -1;
        }
    };
    new MutationObserver(sweep).observe(document.documentElement, { childList: true, subtree: true, attributes: true, attributeFilter: ['class'] });
    document.addEventListener('click', e => {
        if (e.target.closest?.('.lk-ro-off')) { e.preventDefault(); e.stopImmediatePropagation(); }
    }, true);
})();
