// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { progressionSections, progressionTab, progressionTabs, sectionOf, tabsBeside } from '../progressionSections.ts';

const keys = (value, classes) => tabsBeside(progressionTab(value), classes).map(tab => tab.key);

test('a link to a tab opens its section and shows only that section', () => {
    const roster = ['hub', 'itemSets', 'questOverlap', 'raids', 'sightings', 'hunterPets', 'talentBuilds', 'recaps', 'pvp'];
    const character = ['gear', 'upgrades', 'leveling', 'quests', 'reputation', 'training', 'forever'];
    for (const key of roster) assert.deepEqual([sectionOf(progressionTab(key)), keys(key, ['Hunter'])], ['roster', roster], key);
    for (const key of character) assert.deepEqual([sectionOf(progressionTab(key)), keys(key, ['Hunter'])], ['character', character], key);
    assert.equal(roster.length + character.length, progressionTabs.length);
});

test('no tab and an unknown tab open the overview', () => {
    for (const value of [null, '', 'nothing']) assert.equal(progressionTab(value).key, 'hub');
});

test('a section opens on a view of its own', () => {
    for (const section of progressionSections) assert.equal(sectionOf(progressionTab(section.first)), section.key);
});

test('hunter pets needs a hunter unless its link is open', () => {
    assert.equal(keys('hub', ['Mage', 'Demon Hunter', undefined]).includes('hunterPets'), false);
    assert.equal(keys('hub', ['Mage', 'HUNTER']).includes('hunterPets'), true);
    assert.equal(keys('hunterPets', []).includes('hunterPets'), true);
});
