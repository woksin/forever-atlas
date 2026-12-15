// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { buildCoverage } from '../buildCoverage.ts';
import { readCoverage } from '../readCoverage.ts';

const now = new Date('2026-12-08T10:00:00Z');
const stale = new Date('2026-11-08T10:00:00Z');
const recent = new Date('2026-11-08T10:00:01Z');
const columns = ['alchemy', 'herbalism', 'mining', 'cooking', 'fishing'].map(key => ({
    key, name: key, isSecondary: key === 'cooking' || key === 'fishing',
}));
const skill = (key, value = 0, isSkillKnown = true) => ({
    key, reportedKey: key, skill: value, isSkillKnown, source: 'import', recordedAt: stale, listedRecipes: 2,
});
const character = (id, professions, lastPlayedAt, isAlt = true) => ({ id, name: id, professions, lastPlayedAt, isAlt });

test('keeps catalog gaps separate from reported professions whose skill is unobserved', () => {
    const coverage = buildCoverage(columns, [character('A', [skill('alchemy', 0, false), skill('cooking', 0)])], now);
    assert.deepEqual(coverage.gaps.map(profession => profession.key), ['herbalism', 'mining', 'fishing']);
    const { cells } = coverage.rows[0];
    assert.equal(cells.get('alchemy').skill, undefined);
    assert.equal(cells.has('mining'), false);
    assert.equal(cells.get('cooking').skill, 0);
    assert.equal(cells.get('cooking').recordedAt, stale);
    assert.equal(cells.get('cooking').listedRecipes, 2);
});

test('flags only a profession confined to one alt whose last play meets the 30-day threshold', () => {
    const coverage = buildCoverage(columns, [
        character('Old', [skill('alchemy'), skill('cooking')], stale),
        character('New', [skill('herbalism'), skill('cooking')], recent),
        character('Main', [skill('mining')], stale, false),
        character('Unknown', [skill('fishing')]),
    ], now);
    assert.deepEqual(coverage.rarelyPlayedOnly.map(row => [row.profession.key, row.character.id]), [['alchemy', 'Old']]);
});

test('groups matching pairs of primary professions across alts regardless of order or secondaries', () => {
    const coverage = buildCoverage(columns, [
        character('A', [skill('alchemy'), skill('herbalism'), skill('cooking')]),
        character('B', [skill('herbalism'), skill('fishing'), skill('alchemy')]),
        character('C', [skill('alchemy'), skill('cooking')]),
        character('D', [skill('alchemy'), skill('herbalism')], undefined, false),
        character('E', [skill('alchemy'), skill('mining')]),
    ], now);
    assert.deepEqual(coverage.duplicatePairs.map(pair => [pair.professions.map(p => p.key), pair.characters.map(c => c.id)]), [
        [['alchemy', 'herbalism'], ['A', 'B']],
    ]);
});

test('counts only distinct recipes the addon listed for that character and profession', () => {
    const recipe = (recipeId, fields) => ({
        recipe: { recipeId }, characterId: 'A', professionKey: 'legacy:cooking', ...fields,
    });
    const input = readCoverage({
        professionKeys: ['legacy:cooking'],
        characters: [{ characterId: 'A', characterName: 'A', professions: [{ ...skill('legacy:cooking'), professionKey: 'legacy:cooking' }] }],
    }, { columns: [{ key: 'cooking', name: 'Cooking', category: 'secondary' }], characters: [] }, [
        recipe(1), recipe(1, { professionKey: 'cooking' }), recipe(2, { characterId: 'B' }), recipe(3, { professionKey: 'alchemy' }),
    ], { play: [], altIds: new Set() });
    assert.deepEqual(input.columns.map(column => column.key), ['cooking']);
    const coverage = buildCoverage(input.columns, input.characters, now);
    assert.equal(coverage.rows[0].cells.get('cooking').listedRecipes, 1);
});
