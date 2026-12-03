// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('[data-bs-toggle="tooltip"]')
        .forEach(element => bootstrap.Tooltip.getOrCreateInstance(element));
});

document.addEventListener('click', event => {
    if (!(event.target instanceof Element)) {
        return;
    }

    const toggle = event.target.closest('[data-password-toggle]');
    if (!toggle) {
        return;
    }

    const input = toggle.parentElement.querySelector('[data-password-input]');
    if (!(input instanceof HTMLInputElement)) {
        return;
    }

    const showPassword = input.type === 'password';
    const label = showPassword ? toggle.dataset.hideLabel : toggle.dataset.showLabel;
    input.type = showPassword ? 'text' : 'password';
    toggle.setAttribute('aria-label', label);
    toggle.setAttribute('title', label);
    toggle.setAttribute('aria-pressed', String(showPassword));

    const icon = toggle.querySelector('i');
    if (icon) {
        icon.classList.toggle('bi-eye', !showPassword);
        icon.classList.toggle('bi-eye-slash', showPassword);
    }
});
