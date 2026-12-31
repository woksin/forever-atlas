// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { formatNoteValues, translateNote } from '../../../Localization/translateNote.ts';
import { professionNoteText, professionValueKinds } from '../../../Professions/professionNoteText.ts';
import { adviceNoteText, adviceValueKinds, scoreComponentText } from '../adviceNoteText.ts';

const serverKeys = (sources, pattern) => sources.flatMap(source => [...readFileSync(new URL(source, import.meta.url), 'utf8').matchAll(pattern)].map(([, key]) => key)).sort();
const catalogs = [
    {
        name: 'advice', text: adviceNoteText, kinds: adviceValueKinds,
        keys: serverKeys(['../AdviceNotes.cs', '../../../Workshop/Comparison/Compare/WorkshopNotes.cs', '../../../Professions/Catalog/PriceBook.cs'], /"(advice\.[a-z0-9.-]+)"/g),
    },
    {
        name: 'professions', text: professionNoteText, kinds: professionValueKinds,
        keys: serverKeys(['../../../Professions/SkillPath/Plan/Plan.cs', '../../../Professions/Secondary/Overview/Overview.cs', '../../../Professions/Secondary/SecondarySkillRules.cs'], /"(professions\.[a-z0-9.-]+)"/g),
    },
];
const engineSource = readFileSync(new URL('../../Planning/PlanningEngine.cs', import.meta.url), 'utf8');
const scoreNames = [...engineSource.matchAll(/\bnew\("([\w-]+)", (?:null|entry\.GoldRate|entry\.ProgressRate > 0 \? entry\.ProgressRate : null), /g)].map(([, name]) => name).sort();
const scoreNotes = [...new Set([...engineSource.matchAll(/"(ReturnUnknown|InsufficientSpread|Ledger pace is behind a gold goal deadline)"/g)].map(([, note]) => note))].sort();
const positions = template => [...template.matchAll(/\{(\d+)\}/g)].map(([, position]) => position).sort();

for (const locale of ['en', 'nb']) {
    test(`covers the planning score components in ${locale}`, () => {
        assert.notEqual(scoreNames.length, 0);
        assert.notEqual(scoreNotes.length, 0);
        const score = scoreComponentText.forLocale(locale);
        assert.deepEqual(Object.keys(score.names).sort(), scoreNames);
        assert.deepEqual(Object.keys(score.notes).sort(), scoreNotes);
    });
}

for (const { name, text, kinds, keys } of catalogs) {
    for (const locale of ['en', 'nb']) {
        test(`${name} covers exactly the server keys in ${locale}`, () => {
            assert.notEqual(keys.length, 0);
            assert.deepEqual(Object.keys(text.forLocale(locale)).sort(), keys);
        });
    }

    test(`${name} value formatters target existing note keys and used positions`, () => {
        const catalog = text.forLocale('en');
        for (const [key, valueKinds] of Object.entries(kinds)) {
            assert.ok(Object.hasOwn(catalog, key), key);
            valueKinds.forEach((kind, position) => {
                if (kind) assert.ok(positions(catalog[key]).includes(String(position)), `${key} value ${position}`);
            });
        }
    });

    test(`${name} uses the same note values in both languages`, () => {
        const en = text.forLocale('en');
        const nb = text.forLocale('nb');
        for (const key of keys) assert.deepEqual(positions(nb[key]), positions(en[key]), key);
    });
}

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
