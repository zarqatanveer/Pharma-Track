document.addEventListener('click', function (e) {
    const btn = e.target.closest('.password-toggle');
    if (!btn) return;

    const field = btn.closest('.password-field');
    const input = field.querySelector('input');
    const show = input.type === 'password';

    input.type = show ? 'text' : 'password';
    field.classList.toggle('is-visible', show);
    btn.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
    btn.title = show ? 'Hide password' : 'Show password';
});