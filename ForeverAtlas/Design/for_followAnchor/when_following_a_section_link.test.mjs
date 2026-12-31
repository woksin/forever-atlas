import assert from 'node:assert/strict';
import test from 'node:test';
import { followAnchor } from '../followAnchor.ts';

const given = (context, { exists = true, tabIndex = -1 } = {}) => {
    context.mock.timers.enable({ apis: ['setTimeout'] });
    const page = { exists, scrolls: 0, focuses: 0, grow: () => { } };
    const section = { tabIndex, scrollIntoView: () => page.scrolls++, focus: () => page.focuses++ };
    globalThis.window = new EventTarget();
    globalThis.document = { body: {}, getElementById: id => id === 'target' && page.exists ? section : null };
    globalThis.ResizeObserver = class {
        constructor(callback) { this.callback = callback; }
        observe() { page.grow = this.callback; }
        disconnect() { page.grow = () => { }; }
    };
    return page;
};

test('content that loads above the section scrolls to it again but moves focus once', context => {
    const page = given(context);
    followAnchor('target');
    page.grow();
    assert.deepEqual([page.scrolls, page.focuses], [2, 1]);
});

test('a section that appears later is scrolled to and focused', context => {
    const page = given(context, { exists: false });
    followAnchor('target');
    assert.deepEqual([page.scrolls, page.focuses], [0, 0]);
    page.exists = true;
    page.grow();
    assert.deepEqual([page.scrolls, page.focuses], [1, 1]);
});

test('a closed section, and the closed section around it, are opened', context => {
    given(context);
    const around = { tagName: 'DETAILS', open: false, parentElement: null };
    const target = { tagName: 'DETAILS', open: false, parentElement: around, tabIndex: 0, scrollIntoView: () => { } };
    document.getElementById = () => target;
    followAnchor('target');
    assert.deepEqual([target.open, around.open], [true, true]);
});

for (const [reason, end] of [
    ['the user scrolls', () => window.dispatchEvent(new Event('wheel'))],
    ['the page has settled', context => context.mock.timers.tick(10_000)],
    ['the page is left', (_, stop) => stop()],
]) {
    test(`following stops when ${reason}`, context => {
        const page = given(context);
        end(context, followAnchor('target'));
        page.grow();
        assert.equal(page.scrolls, 1);
    });
}
