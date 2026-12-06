// Nút bật/tắt hiện mật khẩu: mọi nút có thuộc tính data-toggle-password
// sẽ đổi ô nhập mật khẩu nằm cùng khung với nó giữa dạng ẩn và dạng hiện.
(function () {
    document.querySelectorAll('[data-toggle-password]').forEach(function (btn) {
        var input = btn.parentElement.querySelector('input');
        if (!input) { return; }

        btn.addEventListener('click', function () {
            var show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.setAttribute('aria-pressed', show ? 'true' : 'false');
            btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');

            var icon = btn.querySelector('i');
            if (icon) { icon.className = show ? 'bi bi-eye-slash' : 'bi bi-eye'; }

            input.focus();
        });
    });
})();
