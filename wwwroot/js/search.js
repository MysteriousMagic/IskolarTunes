(function () {
    'use strict';

    var form = document.getElementById('itSearchForm');
    var input = document.getElementById('itSearchInput');
    var historyPanel = document.getElementById('itSearchHistory');
    var historyKey = 'it-search-history';
    var searchTimer = null;

    if (!form || !input || !historyPanel) return;

    function readHistory() {
        try {
            var value = JSON.parse(localStorage.getItem(historyKey) || '[]');
            if (!Array.isArray(value)) return [];
            var seen = new Set();
            return value.reduce(function (entries, item) {
                if (typeof item !== 'string') return entries;
                var query = item.trim();
                var key = query.toLowerCase();
                if (!query || seen.has(key)) return entries;
                seen.add(key);
                entries.push(query);
                return entries;
            }, []);
        } catch (error) {
            console.error('Could not read search history.', error);
            return [];
        }
    }

    function saveHistory(query) {
        var normalized = query.trim();
        if (!normalized) return;
        var entries = readHistory().filter(function (item) {
            return item.toLocaleLowerCase() !== normalized.toLocaleLowerCase();
        });
        entries.unshift(normalized);
        try { localStorage.setItem(historyKey, JSON.stringify(entries.slice(0, 100))); }
        catch (error) { console.error('Could not save search history.', error); }
    }

    function searchUrl(query) {
        var target = new URL(form.action, window.location.href);
        target.search = '';
        target.searchParams.set('q', query);
        return target.pathname + target.search;
    }

    function closeHistory() {
        historyPanel.hidden = true;
        input.setAttribute('aria-expanded', 'false');
    }

    function renderHistory() {
        historyPanel.replaceChildren();
        readHistory().slice(0, 3).forEach(function (query) {
            var item = document.createElement('button');
            item.type = 'button';
            item.className = 'it-search-history-item';
            item.setAttribute('role', 'listitem');
            item.textContent = query;
            item.setAttribute('aria-label', 'Search for ' + query);
            item.addEventListener('click', function () {
                input.value = query;
                form.requestSubmit();
            });
            historyPanel.appendChild(item);
        });

        var all = document.createElement('a');
        all.className = 'it-search-history-all';
        all.href = '/search/history';
        all.setAttribute('role', 'listitem');
        all.textContent = 'See all history';
        all.addEventListener('click', closeHistory);
        historyPanel.appendChild(all);
        historyPanel.hidden = false;
        input.setAttribute('aria-expanded', 'true');
    }

    function syncInputWithLocation() {
        var current = new URL(window.location.href);
        input.value = current.pathname.toLowerCase() === '/search' ? (current.searchParams.get('q') || '') : '';
    }

    input.addEventListener('focus', renderHistory);
    input.addEventListener('click', renderHistory);
    input.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') closeHistory();
        if (event.key === 'Enter' && searchTimer) {
            clearTimeout(searchTimer);
            searchTimer = null;
        }
    });

    input.addEventListener('input', function () {
        if (searchTimer) clearTimeout(searchTimer);
        var query = input.value.trim();
        if (!query) {
            renderHistory();
            if (new URL(window.location.href).pathname.toLowerCase() === '/search') {
                searchTimer = setTimeout(function () {
                    searchTimer = null;
                    if (window.itNavigate) window.itNavigate('/', { method: 'GET' }, 'replace');
                    else window.location.href = '/';
                }, 250);
            }
            return;
        }

        closeHistory();
        searchTimer = setTimeout(function () {
            searchTimer = null;
            saveHistory(query);
            var url = searchUrl(query);
            if (window.itNavigate) window.itNavigate(url, { method: 'GET' }, 'replace');
            else window.location.href = url;
        }, 250);
    });

    form.addEventListener('submit', function (event) {
        if (searchTimer) {
            clearTimeout(searchTimer);
            searchTimer = null;
        }
        var query = input.value.trim();
        if (!query) {
            event.preventDefault();
            closeHistory();
            if (window.itNavigate) window.itNavigate('/', { method: 'GET' }, 'replace');
            else window.location.href = '/';
            return;
        }
        input.value = query;
        saveHistory(query);
        closeHistory();
    });

    document.addEventListener('click', function (event) {
        if (!form.parentElement.contains(event.target)) closeHistory();
    });
    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape') closeHistory();
    });
    window.addEventListener('it:init-page', syncInputWithLocation);
    window.addEventListener('popstate', syncInputWithLocation);

    function renderFullHistory() {
        var list = document.getElementById('itSearchHistoryAll');
        var empty = document.getElementById('itSearchHistoryEmpty');
        var count = document.getElementById('itSearchHistoryCount');
        if (!list || !empty) return;
        list.replaceChildren();
        var entries = readHistory();
        empty.hidden = entries.length > 0;
        if (count) count.textContent = entries.length + (entries.length === 1 ? ' search' : ' searches');
        entries.forEach(function (query) {
            var item = document.createElement('li');
            var link = document.createElement('a');
            link.href = searchUrl(query);
            link.className = 'it-search-history-link';
            link.setAttribute('aria-label', 'Search again for ' + query);
            var mark = document.createElement('span');
            mark.className = 'it-search-history-mark';
            mark.setAttribute('aria-hidden', 'true');
            var content = document.createElement('span');
            content.className = 'it-search-history-query';
            content.textContent = query;
            var action = document.createElement('span');
            action.className = 'it-search-history-action';
            action.textContent = 'Search again';
            link.appendChild(mark);
            link.appendChild(content);
            link.appendChild(action);
            item.appendChild(link);
            list.appendChild(item);
        });
    }

    syncInputWithLocation();
    renderFullHistory();
    window.addEventListener('it:init-page', renderFullHistory);
})();
