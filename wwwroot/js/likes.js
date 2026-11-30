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
    if (!btn || btn.disabled) return;

    btn.disabled = true;
    try {
        const res = await ttPost(btn.dataset.likeUrl);
        if (window.itCheckSessionExpired(res)) return;
        if (!res.ok) throw new Error('Like request failed with status ' + res.status);

        const data = await res.json();
        const count = btn.querySelector('.tt-count');
        if (typeof data.liked !== 'boolean' || !Number.isInteger(data.count) || !count)
            throw new Error('Like response was invalid');

        btn.classList.toggle('is-liked', data.liked);
        btn.setAttribute('aria-pressed', String(data.liked));
        btn.setAttribute('aria-label', data.liked ? 'Unlike this track' : 'Like this track');
        count.textContent = String(data.count);
    } catch (error) {
        console.error(error);
        reportRequestFailure('Could not update the like. Please try again.');
    } finally {
        btn.disabled = false;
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
