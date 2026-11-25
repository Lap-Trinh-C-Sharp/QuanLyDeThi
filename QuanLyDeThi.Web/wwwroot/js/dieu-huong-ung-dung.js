(() => {
    'use strict';
    const body = document.body;
    const prefix = 'qldt-navigation-v1:';
    const user = body.dataset.appUser;
    const clearTrail = () => {
        try {
            for (let i = sessionStorage.length - 1; i >= 0; i--) {
                const key = sessionStorage.key(i);
                if (key && key.startsWith(prefix)) sessionStorage.removeItem(key);
            }
        } catch { /* The fallback link also works when browser storage is unavailable. */ }
    };
    if (!user) { clearTrail(); return; }
    document.querySelectorAll('.app-main table.table').forEach(table => {
        if (table.closest('.table-responsive')) return;
        const wrapper = document.createElement('div');
        wrapper.className = 'table-responsive';
        wrapper.setAttribute('role', 'region');
        wrapper.setAttribute('aria-label', 'Bảng dữ liệu');
        wrapper.tabIndex = 0;
        table.before(wrapper);
        wrapper.append(table);
    });
    const basePath = body.dataset.appBase || '/';
    const key = prefix + basePath + ':' + user;
    const allowedPath = (value) => {
        if (typeof value !== 'string') return null;
        try {
            const url = new URL(value, location.origin);
            if (url.origin !== location.origin || !url.pathname.startsWith(basePath)) return null;
            const route = url.pathname.slice(basePath.length).split('/')[0].toLowerCase();
            if (route === 'taikhoan') return null;
            return url.pathname + url.search;
        } catch { return null; }
    };
    let trail = [];
    const backLinks = document.querySelectorAll('[data-app-back]');
    backLinks.forEach(link => { link.dataset.backFallback = link.getAttribute('href') || basePath; });
    const save = () => { try { sessionStorage.setItem(key, JSON.stringify(trail)); } catch { } };
    const updateTrail = () => {
        try {
            const stored = JSON.parse(sessionStorage.getItem(key) || '[]');
            trail = Array.isArray(stored) ? stored.slice(-20).map(allowedPath).filter(Boolean) : [];
        } catch { trail = []; }
        const current = allowedPath(location.href);
        if (!current) return;
        const path = new URL(current, location.origin).pathname;
        const prior = trail.findLastIndex(item => new URL(item, location.origin).pathname === path);
        trail = body.dataset.appHome === 'true' ? [current]
            : prior >= 0 ? [...trail.slice(0, prior), current] : [...trail, current].slice(-20);
        save();
        backLinks.forEach(link => link.setAttribute('href', trail.length > 1 ? trail[trail.length - 2] : link.dataset.backFallback));
    };
    updateTrail();
    window.addEventListener('pageshow', event => { if (event.persisted) updateTrail(); });
    backLinks.forEach(link => link.addEventListener('click', event => {
        if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || event.button > 0) return;
        if (trail.length > 1) { trail.pop(); save(); }
        // A normal GET link avoids resubmitting forms or returning to an external site.
    }));
    document.querySelectorAll('[data-app-signout]').forEach(form => form.addEventListener('submit', clearTrail));

    const menuButton = document.querySelector('[data-app-menu]');
    if (menuButton) {
        body.classList.add('app-navigation-ready');
        menuButton.hidden = false;
        const closeMenu = () => { body.classList.remove('app-menu-open'); menuButton.setAttribute('aria-expanded', 'false'); };
        menuButton.addEventListener('click', () => {
            const open = body.classList.toggle('app-menu-open');
            menuButton.setAttribute('aria-expanded', String(open));
        });
        document.addEventListener('keydown', event => { if (event.key === 'Escape') closeMenu(); });
        document.addEventListener('click', event => {
            if (event.target instanceof Element && !event.target.closest('#app-sidebar, [data-app-menu]')) closeMenu();
        });
    }
})();
