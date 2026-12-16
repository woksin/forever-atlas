// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { compareSettingDrift, settingDriftPairs } from '../compareSettingDrift.ts';

const roster = [
    { id: 'a', name: 'First', main: true }, { id: 'b', name: 'Second', main: false },
    { id: 'c', name: 'Third', main: true }, { id: 'd', name: 'Unobserved', main: true },
];
const cache = (modifiedAt, ...entries) => ({ modifiedAt, entries: entries.map(([name, value]) => ({ name, value })) });
const report = { characters: [
    { characterId: 'a', bindings: cache('main-bindings-time', ['F1', 'ACTIONBUTTON1'], ['F9', 'SITORSTAND']), settings: cache('main-settings-time', ['uiScale', '1'], ['useUiScale', '1']) },
    { characterId: 'b', bindings: cache('alt-bindings-time', ['F1', 'ACTIONBUTTON2'], ['F2', 'JUMP']), settings: cache('alt-settings-time', ['uiScale', '0.9'], ['useUiScale', '1']) },
    { characterId: 'c', settings: cache('third-time', ['uiScale', '0.9']) },
    { characterId: 'outside-roster', settings: cache('other-time', ['uiScale', '0.8']) },
] };

test('compares an observed alt only to observed assigned mains', () => {
    const pairs = settingDriftPairs(report, roster);
    assert.deepEqual(pairs.map(pair => [pair.alt.id, pair.main.id]), [['b', 'a'], ['b', 'c']]);
    assert.deepEqual(settingDriftPairs(report, roster.map(character => ({ ...character, main: false }))), []);
});

test('shows both values and file times only for shared entries that differ', () => {
    const [first, second] = settingDriftPairs(report, roster);
    assert.deepEqual(compareSettingDrift(first), [
        { kind: 'bindings', name: 'F1', altValue: 'ACTIONBUTTON2', mainValue: 'ACTIONBUTTON1', altModifiedAt: 'alt-bindings-time', mainModifiedAt: 'main-bindings-time' },
        { kind: 'settings', name: 'uiScale', altValue: '0.9', mainValue: '1', altModifiedAt: 'alt-settings-time', mainModifiedAt: 'main-settings-time' },
    ]);
    assert.deepEqual(compareSettingDrift(second), []);
});
