(function () {
    function token(scope) {
        var el = scope.querySelector('input[name="__RequestVerificationToken"]');
        return el ? el.value : '';
    }

    function announce(message) {
        if (typeof window.itAnnounceStatus === 'function') window.itAnnounceStatus(message);
    }

    function handleSessionExpiry(response) {
        var expired = response.status === 401 || response.status === 0;
        if (response.redirected && response.url) {
            try {
                var finalUrl = new URL(response.url, window.location.href);
                expired = expired || (finalUrl.origin === window.location.origin
                    && /\/(Identity\/)?Account\/Login\/?$/i.test(finalUrl.pathname));
            } catch (error) {
                expired = true;
            }
        }

        if (!expired) return false;

        announce('Your session has expired. Please sign in again.');
        window.setTimeout(function () {
            window.location.href = '/Identity/Account/Login?ReturnUrl=' +
                encodeURIComponent(window.location.pathname + window.location.search);
        }, 1200);
        return true;
    }

    function dialogsRoot() { return document.getElementById('dedicationDialogs'); }

    async function loadInto(url, openId) {
        var root = dialogsRoot();
        if (!root || !url) return;

        try {
            var res = await fetch(url, { credentials: 'same-origin' });
            if (handleSessionExpiry(res)) return;
            if (!res.ok) { announce('Could not load that right now.'); return; }
            root.innerHTML = await res.text();
            var dialog = document.getElementById(openId);
            if (dialog && typeof dialog.showModal === 'function') dialog.showModal();
        } catch (error) {
            announce('Could not load that right now.');
        }
    }

    async function loadWall() {
        var host = document.getElementById('dedicationsWall');
        if (!host || host.dataset.loading === 'true') return;

        function showLoadError() {
            host.replaceChildren();
            var message = document.createElement('p');
            message.className = 'it-muted';
            message.textContent = 'Could not load dedications right now.';
            var retry = document.createElement('button');
            retry.type = 'button';
            retry.className = 'it-link';
            retry.textContent = 'Try again';
            retry.addEventListener('click', loadWall, { once: true });
            host.append(message, retry);
            announce('Could not load dedications right now.');
        }

        var url = host.getAttribute('data-wall-url');
        if (!url) { showLoadError(); return; }

        var controller = new AbortController();
        host.dataset.loading = 'true';
        host.textContent = 'Loading dedications...';
        var timeout = window.setTimeout(function () { controller.abort(); }, 8000);
        try {
            var res = await fetch(url, {
                credentials: 'same-origin',
                redirect: 'manual',
                signal: controller.signal
            });
            if (handleSessionExpiry(res)) return;
            if (!res.ok) { showLoadError(); return; }
            host.innerHTML = await res.text();
        } catch (error) {
            showLoadError();
        } finally {
            window.clearTimeout(timeout);
            host.dataset.loading = 'false';
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', loadWall, { once: true });
    } else {
        loadWall();
    }
    window.addEventListener('it:init-page', loadWall);

    document.addEventListener('click', function (e) {
        var target = e.target instanceof Element ? e.target : null;
        if (!target) return;

        if (target.closest('#dedicateBtn')) {
            var composeRoot = dialogsRoot();
            if (composeRoot) loadInto(composeRoot.getAttribute('data-compose-url'), 'dedicationComposer');
            return;
        }

        var note = target.closest('[data-dedication]');
        if (note) {
            var detailsRoot = dialogsRoot();
            if (detailsRoot) {
                var url = detailsRoot.getAttribute('data-details-url') + '/' + note.getAttribute('data-dedication');
                loadInto(url, 'dedicationReader');
            }
            return;
        }

        var playBtn = target.closest('[data-ded-play]');
        if (playBtn) {
            var id = playBtn.getAttribute('data-ded-play');
            var title = playBtn.getAttribute('data-ded-title') || '';
            var artist = playBtn.getAttribute('data-ded-artist') || '';
            var dialog = playBtn.closest('dialog');
            if (dialog) dialog.close();
            if (typeof window.itPlayTrack === 'function') window.itPlayTrack(id, title, artist);
            return;
        }

        if (target.closest('[data-close-dialog]')) {
            var dlg = target.closest('dialog');
            if (dlg) dlg.close();
            return;
        }

        var reportBtn = target.closest('[data-report]');
        if (reportBtn) {
            var dialogForToken = reportBtn.closest('dialog');
            if (!dialogForToken) return;

            reportBtn.disabled = true;
            var body = new URLSearchParams();
            body.set('id', reportBtn.getAttribute('data-report'));

            fetch('/dedications/report', {
                method: 'POST',
                credentials: 'same-origin',
                headers: {
                    'RequestVerificationToken': token(dialogForToken),
                    'Content-Type': 'application/x-www-form-urlencoded'
                },
                body: body.toString()
            })
                .then(function (res) {
                    if (handleSessionExpiry(res)) return null;
                    if (!res.ok) throw new Error('Report request failed with status ' + res.status);
                    return res.json();
                })
                .then(function (data) {
                    if (!data) return;
                    announce(data.ok ? data.message : (data.message || 'Could not send the report.'));
                })
                .catch(function () { announce('Could not send the report.'); })
                .finally(function () { reportBtn.disabled = false; });
        }
    });

    document.addEventListener('input', function (e) {
        if (e.target && e.target.id === 'dedicationMessage') {
            var counter = document.getElementById('dedicationCounter');
            if (counter) counter.textContent = e.target.value.length + ' / 140';
        }
    });

    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!(form instanceof HTMLFormElement) || form.id !== 'dedicationForm') return;
        e.preventDefault();

        var errorEl = document.getElementById('dedicationError');
        var submitBtn = form.querySelector('button[type="submit"]');
        if (form.dataset.submitting === 'true') return;
        form.dataset.submitting = 'true';
        var canSubmit = submitBtn && !submitBtn.disabled;
        if (submitBtn) submitBtn.disabled = true;
        if (errorEl) { errorEl.hidden = true; errorEl.textContent = ''; }

        fetch(form.action, {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'RequestVerificationToken': token(form) },
            body: new FormData(form)
        })
            .then(function (res) {
                if (handleSessionExpiry(res)) return null;
                if (!res.ok) {
                    return res.json().catch(function () { return {}; }).then(function (data) {
                        var error = new Error(data.message || 'Could not post that right now.');
                        error.userMessage = true;
                        throw error;
                    });
                }
                return res.json();
            })
            .then(function (data) {
                if (!data) return;
                if (data.ok) {
                    var dialog = document.getElementById('dedicationComposer');
                    if (dialog) dialog.close();
                    form.reset();
                    var counter = document.getElementById('dedicationCounter');
                    if (counter) counter.textContent = '0 / 140';
                    if (errorEl) { errorEl.hidden = true; errorEl.textContent = ''; }
                    loadWall();
                    announce('Dedication posted.');
                } else if (errorEl) {
                    errorEl.textContent = data.message || 'Something went wrong.';
                    errorEl.hidden = false;
                }
            })
            .catch(function (error) {
                if (errorEl) {
                    errorEl.textContent = error && error.userMessage
                        ? error.message
                        : 'Could not post that right now.';
                    errorEl.hidden = false;
                }
            })
            .finally(function () {
                form.dataset.submitting = 'false';
                if (submitBtn) submitBtn.disabled = !canSubmit;
            });
    });
})();
