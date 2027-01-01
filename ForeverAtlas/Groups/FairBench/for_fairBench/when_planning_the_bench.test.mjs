// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { fairBenchMessage, planFairBench } from '../fairBench.ts';
import { readFairBench } from '../fairBenchInput.ts';

test('benches exactly the players who have sat out the fewest times and counts tonight', () => {
    const { plan } = planFairBench('Tovin: 3\nMira: 1\nLysa: 5\nBrann', '2');
    assert.deepEqual(plan.bench, [{ name: 'Brann', timesSatOut: 1 }, { name: 'Mira', timesSatOut: 2 }]);
});

test('draws the same bench when tied players change line order and letter case', () => {
    const { plan: original } = planFairBench('Mira: heal\nVika\nBrann\nLysa\nNeri', '2', '0', '1');
    const { plan: changed } = planFairBench('nERI\nlysa\nMIRA: HEAL\nbranN\nvIKA', '2', '0', '1');
    assert.equal(original.bench.length, 3);
    assert.deepEqual(changed.bench.map(({ name }) => name.toLowerCase()), original.bench.map(({ name }) => name.toLowerCase()));
});

test('explains only the players spared from the bench by a role need', () => {
    const { plan } = planFairBench('Mira: healer\nLysa: 1\nNeri: 2\nTovin: tank, 3', '2', '1', '1');
    assert.deepEqual(plan.bench.map(({ name }) => name), ['Lysa', 'Neri']);
    assert.deepEqual(plan.keptForRole, [{ name: 'Mira', role: 'healer' }]);
    assert.deepEqual(plan.missing, []);
});

for (const [description, draft, places, tank, healer, bench, kept, missing] of [
    ['both roles can be filled', 'Mira: tank/healer\nLysa: 1\nTovin: tank, 2', '2', '1', '1', ['Lysa'],
        [{ name: 'Mira', role: 'healer' }], []],
    ['one flexible player cannot fill both roles', 'Mira: tank/healer\nLysa: 1\nNeri: 2\nRuna: 3', '3', '2', '1', ['Lysa'],
        [{ name: 'Mira', role: 'tank' }], [{ role: 'tank', count: 1 }, { role: 'healer', count: 1 }]],
]) {
    test(`keeps the maximum coverage when ${description}`, () => {
        const { plan } = planFairBench(draft, places, tank, healer);
        assert.deepEqual(plan.bench.map(({ name }) => name), bench);
        assert.deepEqual(plan.keptForRole, kept);
        assert.deepEqual(plan.missing, missing);
    });
}

for (const places of ['2', '3']) {
    test(`benches nobody with ${places} places for 2 players`, () => {
        const { plan } = planFairBench('Mira: healer\nBrann', places, '1', '1');
        assert.deepEqual(plan.bench, []);
        assert.deepEqual(plan.keptForRole, []);
        assert.deepEqual(plan.missing, [{ role: 'tank', count: 1 }]);
    });
}

test('reads back the list for next time with only the bench counted, up to 999', () => {
    const { plan } = planFairBench('Mira: TANK, 999\nBrann: 998\nTovin: skade, 999\nRuna: HELBrEDER, 4', '2', '0', '1');
    assert.deepEqual(plan.bench.map(({ timesSatOut }) => timesSatOut), [999, 1000]);
    const next = readFairBench(plan.nextList, '2', '0', '1');
    assert.deepEqual(next.issues, []);
    assert.deepEqual(next.players.map(({ name, roles, timesSatOut }) => ({ name, roles, timesSatOut })), [
        { name: 'Mira', roles: ['tank'], timesSatOut: 999 },
        { name: 'Brann', roles: ['damage'], timesSatOut: 999 },
        { name: 'Tovin', roles: ['damage'], timesSatOut: 999 },
        { name: 'Runa', roles: ['healer'], timesSatOut: 4 },
    ]);
    assert.equal(planFairBench(plan.nextList, '2', '0', '1').state, 'ready');
});

test('packs complete names into chat lines of at most 255 UTF-8 bytes', () => {
    const names = ['龍', '熊', '鯨'].map(name => name.repeat(32) + '🐉');
    const { plan } = planFairBench([...names, 'Mira: 1'].join('\n'), '1');
    const lines = fairBenchMessage(plan, 'Bench', '').split('\n');
    assert.ok(lines.length > 1);
    assert.ok(lines.every(line => Buffer.byteLength(line, 'utf8') <= 255));
    assert.deepEqual(lines.flatMap(line => line.slice('Bench: '.length).split(', ')), plan.bench.map(({ name }) => name));
});
