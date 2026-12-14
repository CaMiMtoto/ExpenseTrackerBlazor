(() => {
    const root = document.documentElement;
    let theme = 'light';
    try { theme = localStorage.getItem('expense-theme') === 'dark' ? 'dark' : 'light'; } catch {}
    const apply = () => {
        root.dataset.bsTheme = theme;
        document.querySelectorAll('[data-theme-toggle]').forEach(button =>
            button.setAttribute('aria-pressed', String(theme === 'dark')));
    };
    apply();
    document.addEventListener('DOMContentLoaded', apply);
    document.addEventListener('click', event => {
        if (!event.target.closest('[data-theme-toggle]')) return;
        theme = theme === 'dark' ? 'light' : 'dark';
        apply();
        try { localStorage.setItem('expense-theme', theme); } catch {}
    });
    window.addEventListener('load', () => window.Blazor?.addEventListener('enhancedload', apply));
})();
