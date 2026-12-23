import assert from 'node:assert/strict';
import test from 'node:test';
import { closeLiveConnectionsOnLeave } from '../liveConnections.ts';

class Source extends EventTarget {
    CLOSED = 2;
    readyState = 1;
    errors = 0;
    constructor() { super(); this.addEventListener('error', () => { this.errors += 1; }); }
    close() { this.readyState = 2; }
}

const page = () => {
    const window = new EventTarget();
    return { open: closeLiveConnectionsOnLeave(window, () => new Source()), hide: () => window.dispatchEvent(new Event('pagehide')),
        show: persisted => window.dispatchEvent(Object.assign(new Event('pageshow'), { persisted })) };
};

test('closes the open connection when the page is left', () => {
    const { open, hide } = page();
    const source = open('/live');
    hide();
    assert.equal(source.readyState, source.CLOSED);
});

test('asks for a new connection when a cached page is restored', () => {
    const { open, hide, show } = page();
    const source = open('/live');
    hide();
    show(true);
    assert.equal(source.errors, 1);
});

test('leaves the connection alone on a normal page load', () => {
    const { open, show } = page();
    const source = open('/live');
    show(false);
    assert.equal(source.errors, 0);
});
