const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const test = require('node:test');
const vm = require('node:vm');

const librarySource = fs.readFileSync(path.join(__dirname, '..', 'wwwroot', 'js', 'library.js'), 'utf8');

class FakeElement {
    constructor(attributes = {}) {
        this.attributes = { ...attributes };
        this.parentElement = null;
        this.listeners = {};
        this.value = '';
        this.disabled = false;
        this.focused = false;
    }
    matches(selector) {
        if (selector === 'form[data-library-auto-submit]') return this.attributes.autoSubmit === true;
        if (selector === '[data-library-create]') return this.attributes.create === true;
        if (selector === '[data-library-name]') return this.attributes.name === true;
        if (selector === 'button[type="submit"]') return this.attributes.submit === true;
        return false;
    }
    closest(selector) {
        for (let current = this; current; current = current.parentElement) {
            if (current.matches(selector)) return current;
        }
        return null;
    }
    getAttribute(name) { return this.attributes[name] ?? null; }
    querySelector(selector) {
        if (selector === '[data-library-name]') return this.nameInput || null;
        if (selector === 'button[type="submit"]') return this.submitButton || null;
        return null;
    }
    addEventListener(name, callback) { (this.listeners[name] ||= []).push(callback); }
    focus() { this.focused = true; }
}

class FakeSelect extends FakeElement { }
class FakeInput extends FakeElement { }
class FakeForm extends FakeElement {
    requestSubmit() { this.submitted = true; }
}
class FakeDialog extends FakeElement {
    showModal() { this.open = true; }
    close() { this.open = false; }
}

function createHarness() {
    const listeners = {};
    const dialogs = new Map();
    const document = {
        addEventListener(name, callback) { (listeners[name] ||= []).push(callback); },
        getElementById(id) { return dialogs.get(id) || null; }
    };
    const sandbox = {
        document,
        Element: FakeElement,
        HTMLDialogElement: FakeDialog,
        HTMLFormElement: FakeForm,
        HTMLInputElement: FakeInput,
        HTMLSelectElement: FakeSelect
    };
    vm.runInNewContext(librarySource, sandbox, { timeout: 1000 });

    return {
        dialogs,
        dispatch(name, event) { (listeners[name] || []).forEach(callback => callback(event)); }
    };
}

test('sort and view changes submit their query form', () => {
    const harness = createHarness();
    const form = new FakeForm({ autoSubmit: true });
    const select = new FakeSelect();
    select.parentElement = form;

    harness.dispatch('change', { target: select });

    assert.equal(form.submitted, true);
});

test('create menu opens the selected dialog and focuses its name field', () => {
    const harness = createHarness();
    const dialog = new FakeDialog();
    const nameInput = new FakeInput({ name: true });
    dialog.nameInput = nameInput;
    harness.dialogs.set('newPlaylistDialog', dialog);
    const opener = new FakeElement({ 'data-library-dialog': 'newPlaylistDialog' });
    opener.matches = selector => selector === '[data-library-dialog]';
    opener.getAttribute = name => name === 'data-library-dialog' ? 'newPlaylistDialog' : null;

    harness.dispatch('click', { target: opener });

    assert.equal(dialog.open, true);
    assert.equal(nameInput.focused, true);
});

test('create buttons enable for non-empty names and submit trimmed values', () => {
    const harness = createHarness();
    const form = new FakeForm({ create: true });
    const input = new FakeInput({ name: true });
    const submit = new FakeElement({ submit: true });
    form.nameInput = input;
    form.submitButton = submit;
    input.parentElement = form;
    input.value = '  My playlist  ';

    harness.dispatch('input', { target: input });
    assert.equal(submit.disabled, false);

    let prevented = false;
    harness.dispatch('submit', { target: form, preventDefault() { prevented = true; } });
    assert.equal(input.value, 'My playlist');
    assert.equal(prevented, false);
});

test('empty create names stay disabled and are prevented from submitting', () => {
    const harness = createHarness();
    const form = new FakeForm({ create: true });
    const input = new FakeInput({ name: true });
    const submit = new FakeElement({ submit: true });
    form.nameInput = input;
    form.submitButton = submit;
    input.parentElement = form;
    input.value = '   ';

    harness.dispatch('input', { target: input });
    assert.equal(submit.disabled, true);

    let prevented = false;
    harness.dispatch('submit', { target: form, preventDefault() { prevented = true; } });
    assert.equal(prevented, true);
    assert.equal(input.focused, true);
});
