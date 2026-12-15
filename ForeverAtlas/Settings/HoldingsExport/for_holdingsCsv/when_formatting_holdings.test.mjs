// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { formatHoldingsCsv } from '../holdingsCsv.ts';

const now = new Date('2026-12-08T10:00:00Z');

const format = (dataset, columns, rows) => formatHoldingsCsv(dataset, rows, new Set(columns), now).content;

test('exports only selected columns in dataset order with a header even without observations', () => {
    assert.equal(format('professions', ['skill', 'profession', 'itemId'], []), 'profession,skill\r\n');
});

test('distinguishes missing values from observed zero and uses invariant numbers', () => {
    const columns = ['currencyName', 'quantity', 'maximum', 'source', 'observedAt', 'ageInDays'];
    const rows = [{ currencyName: '', maximum: null }, { currencyName: 'Gold', quantity: 0, maximum: 12345.5, source: 'imported' }];
    assert.equal(format('currencies', columns, rows), 'currencyName,quantity,maximum,source,observedAt,ageInDays\r\n' +
        'unobserved,unobserved,unobserved,unobserved,unobserved,unobserved\r\n' +
        'Gold,0,12345.5,imported,unobserved,unobserved\r\n');
});

test('exports UTC observation times and whole elapsed days, not calendar dates or negative ages', () => {
    const rows = [
        { observedAt: new Date('2026-12-05T20:00:00+02:00') },
        { observedAt: new Date('2026-12-08T10:01:00Z') },
    ];
    assert.equal(format('roster', ['observedAt', 'ageInDays'], rows), 'observedAt,ageInDays\r\n' +
        '2026-12-05T18:00:00.000Z,2\r\n2026-12-08T10:01:00.000Z,0\r\n');
});

test('escapes commas, quotes and newlines and guards formula prefixes inside quoted and unquoted cells', () => {
    const characterNames = ['=formula()', '+7', '-7', '@name', '  =formula()', '=one("two",\nthree)', 'Some, "quoted"\nname'];
    assert.equal(format('items', ['character'], characterNames.map(character => ({ character }))),
        'character\r\n\'=formula()\r\n\'+7\r\n\'-7\r\n\'@name\r\n\'  =formula()\r\n"\'=one(""two"",\nthree)"\r\n"Some, ""quoted""\nname"\r\n');
});
