// ธีมสี: the cookie "lk-theme" lets the pages before sign-in (login, change password) show the theme last used on this PC.
window.lkTheme = {
    remember: function (key) {
        document.cookie = 'lk-theme=' + encodeURIComponent(key) + '; path=/; max-age=31536000; samesite=lax';
    }
};
