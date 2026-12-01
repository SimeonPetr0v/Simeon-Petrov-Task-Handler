(() => {
    const panel = document.querySelector('[data-password-requirements]');
    if (!panel) {
        return;
    }

    const passwordInput = document.getElementById(panel.dataset.passwordInput);
    const confirmInput = document.getElementById(panel.dataset.confirmInput);
    if (!passwordInput) {
        return;
    }

    const rules = {
        length: (value, item) => value.length >= Number(item.dataset.min),
        lowercase: value => /[a-z]/.test(value),
        uppercase: value => /[A-Z]/.test(value),
        digit: value => /[0-9]/.test(value),
        symbol: value => /[^a-zA-Z0-9]/.test(value),
        unique: (value, item) => new Set(value).size >= Number(item.dataset.min),
        match: value => confirmInput !== null && value.length > 0 && value === confirmInput.value
    };

    const items = Array.from(panel.querySelectorAll('[data-rule]'));

    const update = () => {
        const value = passwordInput.value;
        const touched = value.length > 0;

        for (const item of items) {
            const check = rules[item.dataset.rule];
            const met = check !== undefined && check(value, item);
            const state = met ? 'met' : touched ? 'unmet' : 'pending';

            item.dataset.state = state;
            item.querySelector('[data-icon]').textContent =
                state === 'met' ? '✓' : state === 'unmet' ? '✗' : '○';
        }
    };

    passwordInput.addEventListener('input', update);
    confirmInput?.addEventListener('input', update);
    update();
})();
