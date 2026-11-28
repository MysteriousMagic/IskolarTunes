(function () {
    'use strict';

    var root = document.documentElement;
    var shell = document.querySelector('.st-shell');
    if (!shell) return;

    var saveUrl = shell.getAttribute('data-save-url');
    var tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
    var toastEl = document.getElementById('stToast');
    var toastTimer = null;

    // ---- Toast and saving ----
    function toast(message, isError) {
        toastEl.textContent = message;
        toastEl.classList.toggle('bad', !!isError);
        toastEl.classList.add('show');
        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () { toastEl.classList.remove('show'); }, 1800);
    }

    function save(key, value) {
        var body = new FormData();
        body.append('key', key);
        body.append('value', value);
        body.append('__RequestVerificationToken', tokenInput ? tokenInput.value : '');
        return fetch(saveUrl, { method: 'POST', body: body, credentials: 'same-origin' })
            .then(function (r) {
                if (!r.ok) throw new Error('save failed');
                toast('Saved');
            })
            .catch(function () { toast('Could not save. Please try again.', true); });
    }

    // ---- Apply a setting instantly ----
    function setFlag(name, on) {
        if (on) root.setAttribute(name, ''); else root.removeAttribute(name);
    }

    function apply(key, value) {
        switch (key) {
            case 'theme':
                var theme = value === '1' ? 'light' : 'dark';
                root.setAttribute('data-bs-theme', theme);
                try { localStorage.setItem('it-theme', theme); } catch (e) { }
                break;
            case 'txt':
                var base = window.innerWidth >= 768 ? 16 : 14;
                root.style.fontSize = (base * Number(value) / 100) + 'px';
                break;
            case 'dens':
                root.setAttribute('data-st-dens', value === '1' ? 'compact' : 'comfortable');
                break;
            case 'rmot': setFlag('data-st-rmot', value === '1'); break;
            case 'hic': setFlag('data-st-hic', value === '1'); break;
            case 'focus': setFlag('data-st-focus', value === '1'); break;
        }
    }

    function change(key, value) {
        apply(key, value);
        save(key, value);
    }

    // ---- Controls ----
    function selectChip(group, chip) {
        group.querySelectorAll('.st-chip').forEach(function (c) {
            var is = c === chip;
            c.classList.toggle('on', is);
            c.setAttribute('aria-checked', is ? 'true' : 'false');
        });
    }

    shell.addEventListener('click', function (e) {
        var sw = e.target.closest('.st-switch');
        if (sw && !sw.disabled) {
            var on = sw.getAttribute('aria-checked') !== 'true';
            sw.setAttribute('aria-checked', on ? 'true' : 'false');
            change(sw.getAttribute('data-key'), on ? '1' : '0');
            return;
        }
        var chip = e.target.closest('.st-chip');
        if (chip && !chip.disabled) {
            var group = chip.parentElement;
            selectChip(group, chip);
            change(group.getAttribute('data-key'), chip.getAttribute('data-value'));
        }
    });

    shell.addEventListener('input', function (e) {
        var r = e.target;
        if (!r.classList || !r.classList.contains('st-range')) return;
        r.nextElementSibling.textContent = r.value + (r.getAttribute('data-unit') || '');
        apply(r.getAttribute('data-key'), r.value);
    });

    shell.addEventListener('change', function (e) {
        var r = e.target;
        if (!r.classList || !r.classList.contains('st-range')) return;
        save(r.getAttribute('data-key'), r.value);
    });

    // ---- Apply saved values when the page opens ----
    var themeGroup = shell.querySelector('.st-chips[data-key="theme"]');
    if (themeGroup) {
        var current = root.getAttribute('data-bs-theme') === 'light' ? '1' : '0';
        selectChip(themeGroup, themeGroup.querySelector('.st-chip[data-value="' + current + '"]'));
    }

    shell.querySelectorAll('.st-switch[data-key]:not(:disabled)').forEach(function (sw) {
        apply(sw.getAttribute('data-key'), sw.getAttribute('aria-checked') === 'true' ? '1' : '0');
    });
    shell.querySelectorAll('.st-chips[data-key]').forEach(function (group) {
        var on = group.querySelector('.st-chip.on');
        if (on && group.getAttribute('data-key') !== 'theme') {
            apply(group.getAttribute('data-key'), on.getAttribute('data-value'));
        }
    });
    shell.querySelectorAll('.st-range:not(:disabled)').forEach(function (r) {
        apply(r.getAttribute('data-key'), r.value);
    });

    // ---- Section nav ----
    var sections = Array.prototype.slice.call(shell.querySelectorAll('.st-section'));
    var navItems = Array.prototype.slice.call(shell.querySelectorAll('.st-nav-item'));
    var search = document.getElementById('stSearch');
    var empty = document.getElementById('stEmpty');

    function show(slug) {
        if (!sections.some(function (s) { return s.id === slug; })) slug = sections[0].id;
        sections.forEach(function (s) { s.classList.toggle('active', s.id === slug); });
        navItems.forEach(function (n) {
            n.classList.toggle('active', n.getAttribute('data-section') === slug);
        });
        return slug;
    }

    function clearSearch() {
        search.value = '';
        shell.classList.remove('searching');
        empty.hidden = true;
        sections.forEach(function (s) {
            s.classList.remove('hit');
            s.querySelectorAll('.st-row').forEach(function (row) { row.classList.remove('nomatch'); });
        });
    }

    navItems.forEach(function (item) {
        item.addEventListener('click', function (e) {
            e.preventDefault();
            clearSearch();
            var slug = show(item.getAttribute('data-section'));
            history.replaceState(null, '', '#' + slug);
        });
    });

    show(location.hash.replace('#', ''));

    // ---- Search ----
    search.addEventListener('input', function () {
        var q = search.value.trim().toLowerCase();
        shell.classList.toggle('searching', q.length > 0);
        var any = false;
        sections.forEach(function (s) {
            var hit = false;
            s.querySelectorAll('.st-row').forEach(function (row) {
                var match = !q || row.getAttribute('data-search').indexOf(q) !== -1;
                row.classList.toggle('nomatch', !match);
                if (match) hit = true;
            });
            s.classList.toggle('hit', hit && q.length > 0);
            if (hit && q.length > 0) any = true;
        });
        empty.hidden = q.length === 0 || any;
    });

    // ---- Profile ----
    var profileUrl = shell.getAttribute('data-profile-url');
    var linksBox = document.getElementById('stLinks');
    var linkTpl = document.getElementById('stLinkTpl');
    var addBtn = document.getElementById('stAddLink');
    var saveBtn = document.getElementById('stProfileSave');
    var MAX_LINKS = 10;
    var submittedRows = [];

    if (saveBtn && linksBox && linkTpl && addBtn) {
        var lowerFirst = function (s) { return s.charAt(0).toLowerCase() + s.slice(1); };
        var val = function (el) { var v = el.value.trim(); return v === '' ? null : v; };

        var refreshLink = function (row) {
            var sel = row.querySelector('.st-plat');
            var opt = sel.options[sel.selectedIndex];
            row.querySelector('.st-value').placeholder = opt ? opt.getAttribute('data-ph') : '';
            row.querySelector('.st-label').hidden = sel.value !== 'Other';
        };

        var updateAdd = function () {
            addBtn.disabled = linksBox.children.length >= MAX_LINKS;
        };

        Array.prototype.forEach.call(linksBox.children, refreshLink);
        updateAdd();

        addBtn.addEventListener('click', function () {
            if (linksBox.children.length >= MAX_LINKS) return;
            linksBox.appendChild(linkTpl.content.cloneNode(true));
            refreshLink(linksBox.lastElementChild);
            updateAdd();
            linksBox.lastElementChild.querySelector('.st-value').focus();
        });

        shell.addEventListener('click', function (e) {
            var vbtn = e.target.closest('.st-vbtn');
            if (vbtn) {
                vbtn.parentElement.querySelectorAll('.st-vbtn').forEach(function (b) {
                    b.classList.toggle('on', b === vbtn);
                });
                return;
            }
            var x = e.target.closest('.st-x');
            if (x) {
                x.closest('.st-link').remove();
                updateAdd();
            }
        });

        shell.addEventListener('change', function (e) {
            if (e.target.classList && e.target.classList.contains('st-plat')) {
                refreshLink(e.target.closest('.st-link'));
            }
        });

        var collect = function () {
            var data = {};
            shell.querySelectorAll('[data-pf]').forEach(function (el) {
                data[lowerFirst(el.getAttribute('data-pf'))] = val(el);
            });

            data.publicFields = [];
            shell.querySelectorAll('.st-vis[data-field]').forEach(function (g) {
                var on = g.querySelector('.st-vbtn.on');
                if (on && on.getAttribute('data-vis') === 'public') data.publicFields.push(g.getAttribute('data-field'));
            });

            data.links = [];
            submittedRows = [];
            linksBox.querySelectorAll('.st-link').forEach(function (row) {
                var value = row.querySelector('.st-value').value.trim();
                if (!value) return; // blank rows are ignored
                var on = row.querySelector('.st-vbtn.on');
                submittedRows.push(row);
                data.links.push({
                    platform: row.querySelector('.st-plat').value,
                    label: val(row.querySelector('.st-label')),
                    value: value,
                    isPublic: !!on && on.getAttribute('data-vis') === 'public'
                });
            });
            return data;
        };

        var clearErrors = function () {
            shell.querySelectorAll('.st-err').forEach(function (e) { e.textContent = ''; });
        };

        var showErrors = function (list) {
            var general = false;
            var first = null;
            list.forEach(function (er) {
                var target = null;
                var m = /^Links\[(\d+)\]\./.exec(er.field);
                if (m && submittedRows[Number(m[1])]) {
                    target = submittedRows[Number(m[1])].querySelector('.st-err');
                } else {
                    target = shell.querySelector('.st-err[data-err="' + er.field + '"]');
                }
                if (target) {
                    target.textContent = er.message;
                    if (!first) first = target;
                } else {
                    general = true;
                }
            });
            toast(general ? 'Please check your entries.' : 'Fix the highlighted fields.', true);
            if (first) first.scrollIntoView({ block: 'center', behavior: 'smooth' });
        };

        saveBtn.addEventListener('click', function () {
            clearErrors();
            var payload = collect();
            saveBtn.disabled = true;

            fetch(profileUrl, {
                method: 'POST',
                credentials: 'same-origin',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': tokenInput ? tokenInput.value : ''
                },
                body: JSON.stringify(payload)
            })
                .then(function (r) {
                    return r.json().catch(function () { return {}; }).then(function (body) {
                        return { ok: r.ok, body: body };
                    });
                })
                .then(function (res) {
                    if (res.ok) toast('Profile saved');
                    else if (res.body && res.body.errors) showErrors(res.body.errors);
                    else toast('Could not save. Please try again.', true);
                })
                .catch(function () { toast('Could not save. Please try again.', true); })
                .then(function () { saveBtn.disabled = false; });
        });
    }
})();

