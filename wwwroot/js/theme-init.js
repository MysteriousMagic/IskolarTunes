(function () {
    var theme = 'light';
    try {
        var saved = localStorage.getItem('it-theme');
        if (saved === 'dark' || saved === 'light') {
            theme = saved;
        } else if (typeof window.matchMedia === 'function'
            && window.matchMedia('(prefers-color-scheme: dark)').matches) {
            theme = 'dark';
        }
    } catch (e) { }
    document.documentElement.setAttribute('data-bs-theme', theme);
})();