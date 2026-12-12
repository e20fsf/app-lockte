// ธีมสี: the cookie "lk-theme" lets the pages before sign-in (login, change password) show the theme last used on this PC.
// submits a form by id (the ออกจากระบบ item of the user menu posts the hidden logout form)
window.lkSubmit = function (id) { document.getElementById(id).submit(); };
window.lkTheme = {
    remember: function (key) {
        document.cookie = 'lk-theme=' + encodeURIComponent(key) + '; path=/; max-age=31536000; samesite=lax';
    }
};
