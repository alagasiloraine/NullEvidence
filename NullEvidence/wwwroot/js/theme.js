(() => {
    const root = document.documentElement;
    // Keep the original key so existing workstation preferences carry over.
    const key = 'null-evidence:workstation-theme';
    function apply(value) {
        const day = value === 'day';
        root.dataset.theme = day ? 'day' : 'night';
        root.dataset.bsTheme = day ? 'light' : 'dark';
        const button = document.getElementById('theme-toggle');
        if (button) {
            button.title = day ? 'Switch to night mode' : 'Switch to day mode';
            button.setAttribute('aria-label', button.title);
        }
        window.dispatchEvent(new Event('themechange'));
    }
    function restore() {
        try { apply(localStorage.getItem(key)); }
        catch { apply(root.dataset.theme); }
    }
    restore();
    document.addEventListener('DOMContentLoaded', () => {
        const button = document.getElementById('theme-toggle');
        if (!button) return;
        apply(root.dataset.theme);
        button.addEventListener('click', () => {
            apply(root.dataset.theme === 'day' ? 'night' : 'day');
            try { localStorage.setItem(key, root.dataset.theme); } catch { /* Current page only. */ }
        });
    });
    window.addEventListener('storage', event => {
        if (event.key === key || event.key === null) restore();
    });
    window.addEventListener('pageshow', event => { if (event.persisted) restore(); });
})();
