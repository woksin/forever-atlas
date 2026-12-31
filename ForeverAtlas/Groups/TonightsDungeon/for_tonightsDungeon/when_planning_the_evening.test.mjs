// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { bestPlan, maxDungeons, parseHours, parseWishes, planForEveryone } from '../tonightsDungeon.ts';

const timed = (wishes, minutes = {}) => wishes.dungeons.map(dungeon => ({ ...dungeon, minutes: minutes[dungeon.name] ?? 60 }));
const names = plan => plan.runs.map(run => run.name);

test('a line gives a player, the dungeons and the reasons', () => {
    const { players, dungeons, unread } = parseWishes('Ana: Deadmines (quest, cape), Gnomeregan\n\nBo: deadmines');
    assert.deepEqual(players, ['Ana', 'Bo']);
    assert.deepEqual(dungeons, [
        { name: 'Deadmines', wants: [{ player: 'Ana', reason: 'quest, cape' }, { player: 'Bo' }] },
        { name: 'Gnomeregan', wants: [{ player: 'Ana' }] },
    ]);
    assert.deepEqual(unread, []);
});

test('a player on two lines counts once', () => {
    const { players, dungeons } = parseWishes('Ana: Deadmines (quest)\nana: Deadmines (cape)');
    assert.deepEqual(players, ['Ana']);
    assert.deepEqual(dungeons[0].wants, [{ player: 'Ana', reason: 'quest, cape' }]);
});

test('lines without a name or a dungeon are reported', () =>
    assert.deepEqual(parseWishes('Deadmines\nAna:\n: Deadmines').unread, ['Deadmines', 'Ana:', ': Deadmines']));

test('dungeons over the limit are reported', () => {
    const wishes = parseWishes(`Ana: ${Array.from({ length: maxDungeons + 1 }, (_, index) => `D${index}`).join(', ')}`);
    assert.equal(wishes.dungeons.length, maxDungeons);
    assert.deepEqual(wishes.overLimit, [`D${maxDungeons}`]);
});

test('two runs that help everyone beat the most wanted one', () => {
    const wishes = parseWishes('Ana: A, B\nBo: A, B\nCy: A, C\nDi: C');
    const plan = bestPlan(timed(wishes), wishes.players, 120);
    assert.deepEqual(names(plan), ['A', 'C']);
    assert.deepEqual(plan.leftOut, []);
});

test('with too little time the plan says who is left out', () => {
    const wishes = parseWishes('Ana: A\nBo: A\nCy: B');
    const plan = bestPlan(timed(wishes), wishes.players, 60);
    assert.deepEqual(names(plan), ['A']);
    assert.deepEqual(plan.leftOut, ['Cy']);
    assert.equal(planForEveryone(timed(wishes), wishes.players).minutes, 120);
});

test('the shorter of two equal runs is chosen', () => {
    const wishes = parseWishes('Ana: A, B');
    assert.deepEqual(names(bestPlan(timed(wishes, { A: 90, B: 40 }), wishes.players, 90)), ['B']);
});

test('spare time grants another wish', () => {
    const wishes = parseWishes('Ana: A, B');
    assert.deepEqual(names(bestPlan(timed(wishes), wishes.players, 120)), ['A', 'B']);
});

test('nothing fits when every run is longer than the evening', () => {
    const wishes = parseWishes('Ana: A');
    assert.equal(bestPlan(timed(wishes), wishes.players, 30), undefined);
});

for (const [text, minutes] of [['2', 120], ['2,5', 150], [' 1.75 ', 105], ['0', undefined], ['13', undefined], ['two', undefined]]) {
    test(`"${text}" hours is ${minutes} minutes`, () => assert.equal(parseHours(text), minutes));
}
