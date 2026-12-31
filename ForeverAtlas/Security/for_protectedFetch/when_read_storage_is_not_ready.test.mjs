// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { protectedFetch } from '../localSession.ts';

const url = new URL('https://atlas.example/api/workspaces');
const unavailable = (after = '2') => new Response(null, { status: 503, headers: { 'Retry-After': after } });

const fakeClock = () => {
    let time = 0;
    const delays = [];
    return {
        delays,
        now: () => time,
        wait: async delay => {
            delays.push(delay);
            time += delay;
        },
    };
};

for (const method of ['GET', 'HEAD']) {
    test(`recovers a ${method} read with the same protections on both attempts`, async () => {
        const clock = fakeClock();
        const requests = [];
        const ok = new Response();
        const fetch = protectedFetch(async (input, init) => {
            requests.push(new Request(input, init));
            return requests.length === 1 ? unavailable() : ok;
        }, url, clock);

        const result = await fetch(new Request(url, { method, headers: { Accept: 'application/json' } }));

        assert.equal(result, ok);
        assert.deepEqual(clock.delays, [2000]);
        assert.equal(requests.length, 2);
        for (const request of requests) {
            assert.equal(request.method, method);
            assert.equal(request.headers.get('X-Forever-Atlas-Request'), '1');
            assert.equal(request.headers.get('Accept'), 'application/json');
            assert.equal(request.credentials, 'same-origin');
            assert.equal(request.redirect, 'error');
            assert.equal(request.referrerPolicy, 'origin');
            assert.equal(request.cache, 'no-store');
        }
    });
}

test('retry stays in the protected API if the caller mutates its URL object while waiting', async () => {
    const input = new URL(url);
    const clock = fakeClock();
    const requests = [];
    const fetch = protectedFetch(async target => {
        requests.push(String(target));
        if (requests.length > 1) return new Response();
        return unavailable();
    }, url, { ...clock, wait: async delay => {
        input.hostname = 'other.example';
        await clock.wait(delay);
    } });

    await fetch(input);

    assert.deepEqual(requests, [url.href, url.href]);
});

for (const [name, input, method, response] of [
    ['a command', url, 'POST', unavailable()],
    ['a 500', url, 'GET', new Response(null, { status: 500, headers: { 'Retry-After': '2' } })],
    ['a 429', url, 'GET', new Response(null, { status: 429, headers: { 'Retry-After': '2' } })],
    ['an unmarked 503', url, 'GET', new Response(null, { status: 503 })],
    ['an external read', 'https://other.example/api/workspaces', 'GET', unavailable()],
    ['a non-API read', '/workspaces', 'GET', unavailable()],
]) {
    test(`does not retry ${name}`, async () => {
        const clock = fakeClock();
        let attempts = 0;
        const fetch = protectedFetch(async () => { attempts++; return response; }, url, clock);

        assert.equal(await fetch(input, { method }), response);
        assert.equal(attempts, 1);
        assert.deepEqual(clock.delays, []);
    });
}

test('a command keeps its body and gets the protections', async () => {
    let sent;
    const fetch = protectedFetch(async (input, init) => { sent = new Request(input, init); return new Response(); }, url);

    await fetch(url, { method: 'POST', body: '{}', headers: { Accept: 'application/json' } });

    assert.equal(sent.method, 'POST');
    assert.equal(sent.headers.get('X-Forever-Atlas-Request'), '1');
    assert.equal(sent.headers.get('Accept'), 'application/json');
    assert.equal(sent.credentials, 'same-origin');
    assert.equal(sent.redirect, 'error');
    assert.equal(sent.referrerPolicy, 'origin');
    assert.equal(await sent.text(), '{}');
});

for (const input of ['https://other.example/api/workspaces', '/workspaces']) {
    test(`passes ${input} on untouched`, async () => {
        const init = { method: 'GET', headers: { Accept: 'text/html' } };
        let sent;
        const fetch = protectedFetch(async (...call) => { sent = call; return new Response(); }, url);

        await fetch(input, init);

        assert.equal(sent[0], input);
        assert.equal(sent[1], init);
        assert.deepEqual(init, { method: 'GET', headers: { Accept: 'text/html' } });
    });
}

for (const [after, retries] of [['2', 4], ['7', 1]]) {
    test(`returns the last response after ${retries} retries at ${after}s intervals`, async () => {
        const clock = fakeClock();
        const responses = [];
        const fetch = protectedFetch(async () => {
            const response = unavailable(after);
            responses.push(response);
            return response;
        }, url, clock);

        assert.equal(await fetch(url), responses.at(-1));
        assert.equal(responses.length, 1 + retries);
        assert.deepEqual(clock.delays, Array(retries).fill(Number(after) * 1000));
    });
}

for (const [name, call] of [
    ['a Request', (fetch, signal) => fetch(new Request(url, { signal }))],
    ['a read with a signal option', (fetch, signal) => fetch(url, { signal })],
]) {
    test(`aborting ${name} during the wait rejects and sends no later read`, async () => {
        const controller = new AbortController();
        let attempts = 0;
        const fetch = protectedFetch(async () => { attempts++; return unavailable(); }, url);

        const pending = call(fetch, controller.signal);
        await Promise.resolve(); // The first response has settled and the retry is waiting.
        controller.abort();

        await assert.rejects(pending, { name: 'AbortError' });
        assert.equal(attempts, 1);
    });
}

test('propagates a network error without retrying it', async () => {
    const error = new TypeError('Network error');
    const clock = fakeClock();
    let attempts = 0;
    const fetch = protectedFetch(async () => { attempts++; throw error; }, url, clock);

    await assert.rejects(fetch(url), failure => failure === error);
    assert.equal(attempts, 1);
    assert.deepEqual(clock.delays, []);
});
