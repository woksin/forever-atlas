// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { loadoutMatrix } from '../loadoutMatrix.ts';

const roster = [{ id: 'a', name: 'First', main: true }, { id: 'b', name: 'Second', main: false }, { id: 'c', name: 'Third', main: false }];
const addons = (...entries) => entries.map(([addon, enabled]) => ({ addon, enabled }));
const report = {
    installed: ['Questie', 'Details', 'Auctionator'].map(addon => ({ addon })),
    characters: [
        { characterId: 'a', addons: addons(['Questie', true], ['Auctionator', true]) },
        { characterId: 'b', addons: addons(['questie', false], ['Details', true], ['Removed', true]) },
        { characterId: 'c', addons: [] },
    ],
};

const altCells = assigned => Object.fromEntries(loadoutMatrix(report, assigned, ['details']).rows.map(row => [row.name, row.cells[1]]));

test('flags an observed disabled adapter the main uses, and an enabled add-on marked not wanted', () => {
    const { Questie, Details, Removed, Auctionator } = altCells(roster);
    assert.deepEqual(Questie, { characterId: 'b', state: 'disabled', missingFromAlt: true, unwantedOnAlt: false, adapterDisabled: true });
    assert.deepEqual(Details, { characterId: 'b', state: 'enabled', missingFromAlt: false, unwantedOnAlt: true, adapterDisabled: false });
    assert.deepEqual(Auctionator, { characterId: 'b', state: 'unknown', missingFromAlt: false, unwantedOnAlt: false, adapterDisabled: false });
    assert.equal(Removed.state, 'notInstalled');
});

test('does not choose a surrogate main when none has been assigned', () => {
    const { Questie } = altCells(roster.map(character => ({ ...character, main: false })));
    assert.equal(Questie.missingFromAlt, false);
    assert.equal(Questie.adapterDisabled, true);
});
