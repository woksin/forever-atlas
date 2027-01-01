// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import test from 'node:test';
import ts from 'typescript';

// Node strips types but needs a transform for the verdict enum.
const verdictModule = new URL('../OneMoreRunVerdict.ts', import.meta.url).href;
const hook = registerHooks({ load(url, context, next) {
    if (url !== verdictModule) return next(url, context);
    const source = ts.transpileModule(readFileSync(new URL(url), 'utf8'), {
        compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 },
    }).outputText;
    return { format: 'module', source, shortCircuit: true };
} });
const { planOneMoreRun } = await import('../oneMoreRun.ts');
const { OneMoreRunVerdict } = await import('../OneMoreRunVerdict.ts');
hook.deregister();

const at = (hours, minutes) => hours * 60 + minutes;
const plan = (runs, stop, pause = '', now = at(20, 0)) => {
    const result = planOneMoreRun(runs, stop, pause, now);
    assert.equal(result.state, 'ready');
    return result.plan;
};

test('mixed units and separators count each written duration once', () => {
    const { fit, total, typicalEnd } = plan('42, 1h 5m\n42 min; 1:05 1h; 42m', '20:42');
    assert.deepEqual({ fit, total, typicalEnd }, { fit: 3, total: 6, typicalEnd: at(20, 51) });
});

for (const entry of ['unknown', '0m', '24h', '1:60']) {
    test(`an unreadable run (${entry}) withholds the whole plan and identifies the entry`, () => {
        const result = planOneMoreRun(`5; ${entry}\n1h`, '21:00', '', at(20, 0));
        assert.deepEqual(result, { state: 'incomplete', runs: { kind: 'unreadable', entry }, stop: undefined, breakInvalid: false });
    });
}

test('the plan requires runs and a valid stop, and limits the list and the break', () => {
    assert.deepEqual(planOneMoreRun('', '', '', at(20, 0)), {
        state: 'incomplete', runs: { kind: 'missing' }, stop: 'missing', breakInvalid: false,
    });
    assert.deepEqual(planOneMoreRun('1 '.repeat(31), '24:00', '601', at(20, 0)), {
        state: 'incomplete', runs: { kind: 'tooMany' }, stop: 'invalid', breakInvalid: true,
    });
});

for (const [stop, verdict, fit] of [
    ['20:51', OneMoreRunVerdict.Yes, 2],
    ['20:50', OneMoreRunVerdict.Maybe, 1],
    ['20:49', OneMoreRunVerdict.No, 0],
    ['20:00', OneMoreRunVerdict.No, 0],
]) {
    test(`stopping at ${stop} fits ${fit} runs after the break`, () => {
        const result = plan('40 41', stop, '10');
        assert.deepEqual({ verdict: result.verdict, fit: result.fit }, { verdict, fit });
    });
}

test('a stop after midnight and several runs each allow for their own break', () => {
    const result = plan('20 25 30', '00:59', '5', at(23, 30));
    assert.deepEqual(result, {
        verdict: OneMoreRunVerdict.Yes, fit: 3, total: 3, untilStop: 89,
        typicalEnd: at(24, 0), latestTypicalStart: at(24, 34), latestLongestStart: at(24, 29), typicalRuns: 2,
    });
});

test('the even median rounds up and latest starts are omitted once they have passed', () => {
    const { typicalEnd, latestTypicalStart, latestLongestStart } = plan('40 41', '20:40');
    assert.equal(typicalEnd, at(20, 41));
    assert.equal(latestTypicalStart, undefined);
    assert.equal(latestLongestStart, undefined);
});
