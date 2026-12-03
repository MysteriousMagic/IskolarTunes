function ttToken() {
    const el = document.querySelector('input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
}

async function ttPost(url) {
    return fetch(url, {
        method: 'POST',
        credentials: 'same-origin',
        redirect: 'manual',
        headers: { 'RequestVerificationToken': ttToken() }
    });
}

function reportRequestFailure(message) {
    if (typeof window.itAnnounceStatus === 'function') {
        window.itAnnounceStatus(message);
    } else {
        console.error(message);
    }
}

document.addEventListener('click', async (e) => {
    const target = e.target instanceof Element ? e.target : null;
    const btn = target && target.closest('.tt-like');
    if (!btn) return;
    e.stopPropagation();
    if (btn.disabled) return;

    btn.disabled = true;
    try {
        const res = await ttPost(btn.dataset.likeUrl);
        if (window.itCheckSessionExpired(res)) return;
        if (!res.ok) throw new Error('Like request failed with status ' + res.status);

        const body = await res.json();
        const data = body && body.data ? body.data : body;
        const count = btn.querySelector('.tt-count');
        if (typeof data.liked !== 'boolean' || !Number.isInteger(data.count) || !count)
            throw new Error('Like response was invalid');

        btn.classList.toggle('is-liked', data.liked);
        btn.setAttribute('aria-pressed', String(data.liked));
        btn.setAttribute('aria-label', data.liked ? 'Unlike this track' : 'Like this track');
        count.textContent = String(data.count);
        window.dispatchEvent(new CustomEvent('favorite:changed', {
            detail: { trackId: Number(btn.dataset.trackId), liked: data.liked, count: data.count, favoriteCount: data.favoriteCount }
        }));
    } catch (error) {
        console.error(error);
        reportRequestFailure('Could not update the like. Please try again.');
    } finally {
        btn.disabled = false;
    }
}, true);

window.addEventListener('favorite:changed', (event) => {
    const detail = event.detail || {};
    if (!Number.isInteger(Number(detail.trackId)) || typeof detail.liked !== 'boolean') return;

    document.querySelectorAll('.tt-like').forEach((button) => {
        if (Number(button.dataset.trackId) !== Number(detail.trackId)) return;
        button.classList.toggle('is-liked', detail.liked);
        button.setAttribute('aria-pressed', String(detail.liked));
        button.setAttribute('aria-label', detail.liked ? 'Unlike this track' : 'Like this track');
        const count = button.querySelector('.tt-count');
        if (count && Number.isInteger(detail.count)) count.textContent = String(detail.count);
    });

    const library = document.getElementById('itLibraryLink');
    if (library && Number.isInteger(detail.favoriteCount)) {
        library.textContent = detail.favoriteCount > 0 ? 'Library (' + detail.favoriteCount + ')' : 'Library';
    }
});

const recordedPlays = new Set();
const pendingPlays = new Map();

function recordPlay(trackId, url) {
    const id = String(trackId);
    if (!id || !url || recordedPlays.has(id)) return Promise.resolve();
    if (pendingPlays.has(id)) return pendingPlays.get(id);

    const request = ttPost(url)
        .then((res) => {
            if (window.itCheckSessionExpired(res)) return;
            if (!res.ok) throw new Error('Play request failed with status ' + res.status);
            recordedPlays.add(id);
        })
        .catch((error) => {
            console.error(error);
            reportRequestFailure('Could not record this play. Please try again.');
        })
        .finally(() => pendingPlays.delete(id));

    pendingPlays.set(id, request);
    return request;
}

document.addEventListener('play', (event) => {
    if (!(event.target instanceof HTMLAudioElement)) return;
    recordPlay(event.target.dataset.trackId, event.target.dataset.playUrl);
}, true);
