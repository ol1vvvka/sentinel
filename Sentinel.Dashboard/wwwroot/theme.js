window.sentinelTheme = {
    init() {
        let theme;
        try { theme = localStorage.getItem('sentinel.theme'); } catch {}
        document.documentElement.dataset.theme = theme === 'light' || theme === 'dark'
            ? theme : matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
    },
    set(theme) {
        const root = document.documentElement;
        root.dataset.theme = theme;
        try { localStorage.setItem('sentinel.theme', root.dataset.theme); } catch {}
    }
};
window.sentinelTheme.init();
