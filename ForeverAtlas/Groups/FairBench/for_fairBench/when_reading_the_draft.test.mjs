// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { planFairBench } from '../fairBench.ts';
import { readFairBench } from '../fairBenchInput.ts';

test('reads optional roles and counts, including both languages in the same list', () => {
    const { players, places, needs, issues } = readFairBench(
        'Mira: TaNk/HELBrEDER, 2\r\nBrann: 5\nLysa: heal\n\nTovin\nNeri: healer\nVika: damage\nSorin: DPS\nRuna: SKADE',
    );
    assert.deepEqual(issues, []);
    assert.equal(places, 25);
    assert.deepEqual(needs, { tank: 0, healer: 0 });
    assert.deepEqual(players.map(({ name, roles, timesSatOut }) => [name, roles, timesSatOut]), [
        ['Mira', ['tank', 'healer'], 2],
        ['Brann', ['damage'], 5],
        ['Lysa', ['healer'], 0],
        ['Tovin', ['damage'], 0],
        ['Neri', ['healer'], 0],
        ['Vika', ['damage'], 0],
        ['Sorin', ['damage'], 0],
        ['Runa', ['damage'], 0],
    ]);
});

for (const [draft, kind] of [
    ['Mira: tank: 2', 'unreadable'],
    ['Mira: tank/unknown', 'role'],
    ['Mira: tank, -1', 'count'],
    ['Mira: 1.5', 'count'],
    ['Mira: 1000', 'count'],
    ['M'.repeat(41), 'nameLength'],
    ['龍'.repeat(34), 'nameLength'],
]) {
    test(`withholds the plan and locates ${kind} for ${draft}`, () => {
        assert.deepEqual(planFairBench(`Brann\n\n${draft}`), { state: 'invalid', issues: [{ kind, lines: [3] }] });
    });
}

test('reports both lines when a name is repeated in different case', () => {
    assert.deepEqual(readFairBench('Mira: tank\n\nBrann\n  miRA: healer, 2').issues, [{ kind: 'duplicate', lines: [1, 4] }]);
});

test('accepts 80 players, then locates the first player beyond the limit', () => {
    const lines = Array.from({ length: 81 }, (_, index) => `Player ${index + 1}`);
    assert.deepEqual(readFairBench(lines.slice(0, 80).join('\n')).issues, []);
    assert.deepEqual(readFairBench(lines.join('\n')).issues, [{ kind: 'playerLimit', lines: [81] }]);
});

for (const [places, tank, healer, kind] of [
    ['0', '0', '0', 'places'],
    ['41', '0', '0', 'places'],
    ['1.5', '0', '0', 'places'],
    ['2', '-1', '0', 'tankNeed'],
    ['2', '0', '0.5', 'healerNeed'],
    ['2', '1', '2', 'needTotal'],
]) {
    test(`withholds the plan for places ${places}, tanks ${tank}, healers ${healer}`, () => {
        assert.deepEqual(planFairBench('Mira', places, tank, healer), { state: 'invalid', issues: [{ kind, lines: [] }] });
    });
}
