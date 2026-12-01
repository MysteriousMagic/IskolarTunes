const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const playerSource = fs.readFileSync(path.join(__dirname, '..', 'wwwroot', 'js', 'player.js'), 'utf8');

class FakeClassList {
    constructor() { this.values = new Set(); }
    add(value) { this.values.add(value); }
    remove(value) { this.values.delete(value); }
    toggle(value, force) {
        const shouldAdd = force === undefined ? !this.values.has(value) : force;
        if (shouldAdd) this.values.add(value); else this.values.delete(value);
        return shouldAdd;
    }
}

class FakeElement {
    constructor(attributes = {}) {
        this.attributes = { ...attributes };
        this.children = [];
        this.listeners = {};
        this.classList = new FakeClassList();
        this.style = { setProperty() { } };
        this.value = '';
        this.disabled = false;
        this._textContent = '';
    }
    get textContent() { return this._textContent; }
    set textContent(value) { this._textContent = String(value); this.children = []; }
    getAttribute(name) { return Object.hasOwn(this.attributes, name) ? this.attributes[name] : null; }
    setAttribute(name, value) { this.attributes[name] = String(value); }
    removeAttribute(name) { delete this.attributes[name]; }
    appendChild(child) { this.children.push(child); return child; }
    addEventListener(name, callback) { (this.listeners[name] ||= []).push(callback); }
    dispatch(name, event = {}) { (this.listeners[name] || []).forEach(callback => callback(event)); }
    querySelector() { return null; }
    querySelectorAll() { return []; }
    closest() { return null; }
}

class FakeAudio extends FakeElement {
    constructor() {
        super();
        this.src = '';
        this.currentTime = 0;
        this.duration = 180;
        this.volume = 1;
        this.paused = true;
        this.playCalls = 0;
    }
    getAttribute(name) { return name === 'src' ? (this.src || null) : super.getAttribute(name); }
    removeAttribute(name) { if (name === 'src') this.src = ''; else super.removeAttribute(name); }
    play() { this.playCalls++; this.paused = false; this.dispatch('play'); return Promise.resolve(); }
    pause() { this.paused = true; this.dispatch('pause'); }
    load() { }
}

function createPlayer({ queue = [], pageTracks = [], prefs = {}, saved = null } = {}) {
    const storage = new Map();
    if (saved) storage.set('it-player', JSON.stringify(saved));
    const localStorage = {
        getItem(key) { return storage.has(key) ? storage.get(key) : null; },
        setItem(key, value) { storage.set(key, String(value)); }
    };
    const audio = new FakeAudio();
    const root = new FakeElement({
        'data-audio-url': '/media/audio/',
        'data-cover-url': '/media/cover/',
        'data-play-url': '/tracks/recordplay',
        'data-like-url': '/tracks/togglelike'
    });
    const home = new FakeElement({ 'data-start': String(queue[0]?.id || '') });
    const initialQueue = queue.map(track => new FakeElement({
        'data-id': String(track.id),
        'data-title': track.title || '',
        'data-artist': track.artist || '',
        'data-genre': track.genre || '',
        'data-has-cover': String(track.hasCover === true),
        'data-liked': track.liked ? '1' : '0',
        'data-likes': String(track.likes || 0)
    }));
    const pagePlayElements = pageTracks.map(track => new FakeElement({
        'data-play': String(track.id),
        'data-title': track.title || '',
        'data-artist': track.artist || '',
        'data-genre': track.genre || '',
        'data-has-cover': String(track.hasCover === true)
    }));
    const ids = new Map([
        ['itPersistentPlayer', root], ['audio', audio], ['itPlayer', home],
        ['itSeek', new FakeElement()], ['itTime', new FakeElement()], ['itDur', new FakeElement()],
        ['itVolume', new FakeElement()], ['itRepeat', new FakeElement({ 'data-action': 'repeat' })],
        ['itQueue', new FakeElement()], ['itStops', new FakeElement()], ['itNowPlaying', new FakeElement()]
    ]);
    const documentListeners = {};
    const windowListeners = {};
    let playRequests = 0;

    const document = {
        body: new FakeElement(),
        documentElement: new FakeElement(),
        scripts: [],
        getElementById(id) { return ids.get(id) || null; },
        querySelector() { return null; },
        querySelectorAll(selector) {
            if (selector === '#itInitialQueue li') return initialQueue;
            if (selector === '[data-play]') return pagePlayElements;
            if (selector === '[data-action="repeat"]') return [ids.get('itRepeat')];
            return [];
        },
        createElement() { return new FakeElement(); },
        addEventListener(name, callback) { (documentListeners[name] ||= []).push(callback); }
    };
    const sandbox = {
        document,
        localStorage,
        itPrefs: { read: () => ({ ...prefs }) },
        itCheckSessionExpired: () => false,
        itAnnounceStatus() { },
        addEventListener(name, callback) { (windowListeners[name] ||= []).push(callback); },
        dispatchEvent(event) { (windowListeners[event.type] || []).forEach(callback => callback(event)); },
        matchMedia() { return { matches: false }; },
        Audio: FakeAudio,
        Element: FakeElement,
        CustomEvent: class { constructor(type, options = {}) { this.type = type; this.detail = options.detail; } },
        URLSearchParams,
        fetch() { playRequests++; return Promise.resolve({ ok: true, status: 204, type: 'basic' }); },
        setInterval() { return 1; },
        clearInterval() { },
        setTimeout() { return 1; },
        clearTimeout() { },
        console
    };
    sandbox.window = sandbox;
    vm.runInNewContext(playerSource, sandbox, { timeout: 1000 });

    return {
        player: sandbox.itPlayer,
        playTrack: sandbox.itPlayTrack,
        audio,
        elements: ids,
        localStorage,
        playRequests: () => playRequests,
        click(target) {
            const event = { target, defaultPrevented: false };
            (documentListeners.click || []).forEach(callback => callback(event));
        }
    };
}

test('loads the Home queue but persists no favorite data', () => {
    const player = createPlayer({ queue: [{ id: 4, title: 'Track', artist: 'Artist', genre: 'OPM', liked: true, likes: 8 }] });

    assert.equal(player.player.getCurrentTrack().liked, true);
    const saved = JSON.parse(player.localStorage.getItem('it-player'));
    assert.deepEqual(JSON.parse(JSON.stringify(saved.queue[0])), {
        id: 4, title: 'Track', artist: 'Artist', genre: 'OPM', hasCover: false
    });
    assert.equal(Object.hasOwn(saved, 'playing'), false);
});

test('plays a track outside the restored queue through the persistent audio element', () => {
    const player = createPlayer({ queue: [{ id: 4, title: 'Track', artist: 'Artist' }] });

    player.playTrack(9, 'New track', 'New artist');

    assert.equal(player.player.getCurrentTrack().id, 9);
    assert.equal(player.audio.src, '/media/audio/9');
    assert.equal(player.audio.playCalls, 1);
});

test('plays a track in the supplied context order', () => {
    const player = createPlayer({ queue: [
        { id: 4, title: 'First', artist: 'Artist' },
        { id: 5, title: 'Second', artist: 'Artist' },
        { id: 6, title: 'Third', artist: 'Artist' }
    ] });

    player.player.playTrack(5, [6, 5, 4]);

    assert.deepEqual(JSON.parse(JSON.stringify(player.player.getState().queue.map(track => track.id))), [6, 5, 4]);
    assert.equal(player.player.getCurrentTrack().id, 5);
});

test('records a play after 30 seconds of playback, but not in a private session', () => {
    const normal = createPlayer({ queue: [{ id: 4, title: 'Track', artist: 'Artist' }] });
    normal.player.playTrack(4, 'Track', 'Artist');
    normal.audio.dispatch('playing');
    for (let second = 1; second < 30; second++) {
        normal.audio.currentTime = second;
        normal.audio.dispatch('timeupdate');
    }
    assert.equal(normal.playRequests(), 0);
    normal.audio.currentTime = 30;
    normal.audio.dispatch('timeupdate');
    assert.equal(normal.playRequests(), 1);

    const privateSession = createPlayer({ queue: [{ id: 4, title: 'Track', artist: 'Artist' }], prefs: { priv: '1' } });
    privateSession.player.playTrack(4, 'Track', 'Artist');
    privateSession.audio.dispatch('playing');
    for (let second = 1; second <= 35; second++) {
        privateSession.audio.currentTime = second;
        privateSession.audio.dispatch('timeupdate');
    }
    assert.equal(privateSession.playRequests(), 0);
});

test('a favorite click never reaches the player playback handler', () => {
    const player = createPlayer({ queue: [{ id: 4, title: 'Track', artist: 'Artist' }] });
    const likeButton = new FakeElement();
    likeButton.closest = selector => selector === '.tt-like' ? likeButton : null;

    player.click(likeButton);

    assert.equal(player.audio.playCalls, 0);
});

test('scrubbing updates playback position and elapsed time, then follows playback time', () => {
    const player = createPlayer({ queue: [{ id: 4, title: 'Track', artist: 'Artist' }] });
    const seek = player.elements.get('itSeek');

    seek.value = '50';
    seek.dispatch('input');

    assert.equal(player.audio.currentTime, 90);
    assert.equal(player.elements.get('itTime').textContent, '1:30');
    assert.equal(player.elements.get('itDur').textContent, '3:00');
    assert.equal(seek.getAttribute('aria-valuetext'), '1:30 of 3:00');

    seek.dispatch('change');
    player.audio.currentTime = 100;
    player.audio.dispatch('timeupdate');

    assert.equal(seek.value, String(100 / 180 * 100));
    assert.equal(player.elements.get('itTime').textContent, '1:40');
});

test('repeat all and one are active and visually distinct from repeat off', () => {
    const player = createPlayer({ queue: [{ id: 4, title: 'Track', artist: 'Artist' }] });
    const repeat = player.elements.get('itRepeat');
    repeat.closest = selector => selector === '[data-action]' ? repeat : null;

    player.click(repeat);
    assert.equal(repeat.getAttribute('data-repeat-mode'), 'all');
    assert.equal(repeat.getAttribute('aria-pressed'), 'true');
    assert.equal(repeat.classList.values.has('on'), true);

    player.click(repeat);
    assert.equal(repeat.getAttribute('data-repeat-mode'), 'one');
    assert.equal(repeat.textContent, '↻¹');
    assert.equal(repeat.classList.values.has('on'), true);

    player.click(repeat);
    assert.equal(repeat.getAttribute('data-repeat-mode'), 'off');
    assert.equal(repeat.getAttribute('aria-pressed'), 'false');
    assert.equal(repeat.classList.values.has('on'), false);
});

test('clicking the fifth journey stop plays the fifth queue track', () => {
    const player = createPlayer({ queue: [1, 2, 3, 4, 5].map(id => ({ id, title: 'Track ' + id, artist: 'Artist' })) });
    const stops = player.elements.get('itStops').children[0].children[1].children;

    stops[4].dispatch('click');

    assert.equal(player.player.getState().index, 4);
    assert.equal(player.player.getCurrentTrack().id, 5);
});

test('tracks available on the current page can be added to the queue', () => {
    const player = createPlayer({
        queue: [{ id: 4, title: 'Current', artist: 'Artist' }],
        pageTracks: [{ id: 9, title: 'New track', artist: 'Other artist', genre: 'OPM', hasCover: true }]
    });
    const addButton = player.elements.get('itQueue').children[1].children[1].children[0].children[1];

    addButton.dispatch('click');

    assert.deepEqual(JSON.parse(JSON.stringify(player.player.getState().queue.map(track => track.id))), [4, 9]);
    assert.equal(player.localStorage.getItem('it-player') !== null, true);

    player.elements.get('itStops').children[0].children[1].children[1].dispatch('click');
    assert.equal(player.player.getCurrentTrack().id, 9);
});
