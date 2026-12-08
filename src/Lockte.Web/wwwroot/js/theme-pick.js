// ธีมสี: the cookie "lk-theme" lets the pages before sign-in (login, change password) show the theme last used on this PC.
window.lkTheme = {
    remember: function (key) {
        document.cookie = 'lk-theme=' + encodeURIComponent(key) + '; path=/; max-age=31536000; samesite=lax';
    }
};

// หน้า login (static HTML): choosing a theme repaints at once, keeping what is already typed, and is sent with the sign-in.
document.addEventListener('change', function (e) {
    var select = e.target;
    if (select.id !== 'theme-pick') return;
    document.getElementById('lk-theme-css').textContent = select.selectedOptions[0].dataset.css;
    document.getElementById('theme-picked').value = select.value;
    window.lkTheme.remember(select.value);
});
