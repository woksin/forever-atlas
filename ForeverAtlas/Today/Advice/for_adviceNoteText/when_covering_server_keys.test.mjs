// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { formatNoteValues, translateNote } from '../../../Localization/translateNote.ts';
import { adviceNoteText, adviceValueKinds, scoreComponentText } from '../adviceNoteText.ts';

const sources = ['../AdviceNotes.cs', '../../../Workshop/Comparison/Compare/WorkshopNotes.cs', '../../../Professions/Catalog/PriceBook.cs'];
const serverKeys = sources.flatMap(source => [...readFileSync(new URL(source, import.meta.url), 'utf8').matchAll(/"(advice\.[a-z0-9.-]+)"/g)].map(([, key]) => key)).sort();
const engineSource = readFileSync(new URL('../../Planning/PlanningEngine.cs', import.meta.url), 'utf8');
const scoreNames = [...engineSource.matchAll(/\bnew\("([\w-]+)", (?:null|entry\.GoldRate|entry\.ProgressRate > 0 \? entry\.ProgressRate : null), /g)].map(([, name]) => name).sort();
const scoreNotes = [...new Set([...engineSource.matchAll(/"(ReturnUnknown|InsufficientSpread|Ledger pace is behind a gold goal deadline)"/g)].map(([, note]) => note))].sort();
const positions = template => [...template.matchAll(/\{(\d+)\}/g)].map(([, position]) => position).sort();

for (const locale of ['en', 'nb']) {
    test(`covers exactly the server keys in ${locale}`, () => {
        assert.notEqual(serverKeys.length, 0);
        assert.deepEqual(Object.keys(adviceNoteText.forLocale(locale)).sort(), serverKeys);
    });

    test(`covers the planning score components in ${locale}`, () => {
        assert.notEqual(scoreNames.length, 0);
        assert.notEqual(scoreNotes.length, 0);
        const score = scoreComponentText.forLocale(locale);
        assert.deepEqual(Object.keys(score.names).sort(), scoreNames);
        assert.deepEqual(Object.keys(score.notes).sort(), scoreNotes);
    });
}

test('value formatters target existing note keys and used positions', () => {
    const catalog = adviceNoteText.forLocale('en');
    for (const [key, kinds] of Object.entries(adviceValueKinds)) {
        assert.ok(Object.hasOwn(catalog, key), key);
        kinds.forEach((kind, position) => {
            if (kind) assert.ok(positions(catalog[key]).includes(String(position)), `${key} value ${position}`);
        });
    }
});

test('both languages use the same note values', () => {
    const en = adviceNoteText.forLocale('en');
    const nb = adviceNoteText.forLocale('nb');
    for (const key of serverKeys) assert.deepEqual(positions(nb[key]), positions(en[key]), key);
});

for (const [key, values] of [
    ['advice.unrecognised', []],
    ['advice.sales-quote-evidence', ['Market', 'unrecognised', '', '', 'median-of-7d-snapshot-medians-v1']],
]) {
    test(`keeps the server sentence when ${key} cannot be translated`, () => {
        const note = { key, values, text: 'Server wording.' };
        const formatted = formatNoteValues(note, adviceValueKinds, {
            priceConfidence: value => value === 'high' ? 'høy' : undefined,
            optionalCopper: () => 'ukjent',
            referenceMethod: () => 'median',
        });
        assert.equal(translateNote(formatted, adviceNoteText.forLocale('nb')), note.text);
    });
}
