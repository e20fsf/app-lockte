// เมนู: กดตัวเลขบนคีย์บอร์ดเพื่อเข้าเมนูข้อนั้นทันที (แก้ไข 12/12/2569).
// On a menu page (.menu-page) the digits typed pick the item with that number. When no longer number can start with the digits
// typed (e.g. "3" on a page of 9 items, or "12" on a page of 15) the item opens at once; otherwise ("1" on a page of 15) it opens
// after a short pause, or straight away on Enter. Backspace / Escape = กลับเมนูเดิม. Typing in a box is left alone.
(function () {
    var typed = "", timer = null, WAIT_MS = 700;

    function items() { return Array.prototype.slice.call(document.querySelectorAll(".menu-page a.menu-item")); }

    function mark(number) {
        items().forEach(function (a, i) { a.classList.toggle("menu-key-picked", number !== null && i + 1 === number); });
    }

    function reset() { typed = ""; clearTimeout(timer); timer = null; mark(null); }

    function open() {
        var number = parseInt(typed, 10), list = items();
        reset();
        if (number >= 1 && number <= list.length) list[number - 1].click();
    }

    document.addEventListener("keydown", function (e) {
        if (!document.querySelector(".menu-page") || e.ctrlKey || e.altKey || e.metaKey) return;
        var t = e.target;
        if (t && (t.isContentEditable || /^(INPUT|TEXTAREA|SELECT)$/.test(t.tagName))) return;
        var digit = /^[0-9]$/.test(e.key) ? e.key : (/^Numpad[0-9]$/.test(e.code) ? e.code.slice(6) : null);
        if (digit !== null) {
            var count = items().length, next = typed + digit, number = parseInt(next, 10);
            if (number < 1 || number > count) { reset(); return; } // no such item: start again
            e.preventDefault();
            typed = next;
            clearTimeout(timer);
            mark(number);
            if (number * 10 > count) open(); // no longer number can follow: open now
            else timer = setTimeout(open, WAIT_MS);
            return;
        }
        if (e.key === "Enter" && typed) { e.preventDefault(); open(); return; }
        if ((e.key === "Backspace" || e.key === "Escape") && !typed) {
            var back = document.querySelector(".menu-page a.menu-back");
            if (back) { e.preventDefault(); back.click(); }
            return;
        }
        if (e.key === "Escape") reset();
    });
})();
