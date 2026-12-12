// หน้าต่างเลือก ลูกค้า สินค้า ผู้ขาย วัตถุดิบ (แก้ไข 12/12/2569): the ★ ปักหมุด of each user are kept in this browser,
// and the row picked with the arrow keys is kept in view.
window.lkPick = {
    pins: function (key) {
        try { return JSON.parse(localStorage.getItem("lk-pins:" + key) || "[]"); } catch (e) { return []; }
    },
    savePins: function (key, codes) { localStorage.setItem("lk-pins:" + key, JSON.stringify(codes)); },
    show: function (id) { var el = document.getElementById(id); if (el) el.scrollIntoView({ block: "nearest" }); }
};
