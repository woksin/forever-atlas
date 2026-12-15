// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import test from 'node:test';
import { appraise, maxAppraisalLines } from '../appraise.ts';

const catalog = {
    idByName: new Map([['runecloth', 14047], ['mooncloth', 14342], ['elixir of the mongoose 2', 9]]),
    nameById: new Map([[14047, 'Runecloth'], [14342, 'Mooncloth']]),
    askById: new Map([[14047, 100], [14342, null]]),
};

test('quantity forms, links and duplicates merge into one valued row', () => {
    const result = appraise([
        '20x Runecloth', 'runecloth x5', 'Runecloth\t3', 'Runecloth 2', '[Runecloth]',
        '|cff1eff00|Hitem:14047::::::::60:::::|h[Runecloth]|h|r',
    ].join('\n'), catalog);
    assert.deepEqual(result.rows, [{ itemId: 14047, name: 'Runecloth', quantity: 32, unitCopper: 100, valueCopper: 3200 }]);
    assert.deepEqual(result.unmatched, []);
});

test('lines without an ask or a match are counted, not valued as zero', () => {
    const result = appraise('Runecloth\nMooncloth\nNot an item', catalog);
    assert.equal(result.totalCopper, 100);
    assert.equal(result.withoutValue, 1);
    assert.deepEqual(result.unmatched, ['Not an item']);
});

test('a name ending in a number matches before the number is read as a quantity', () => {
    assert.equal(appraise('Elixir of the Mongoose 2', catalog).rows[0].itemId, 9);
});

test('lines past the cap are not read', () => {
    const result = appraise('Runecloth\n'.repeat(maxAppraisalLines + 10), catalog);
    assert.equal(result.rows[0].quantity, maxAppraisalLines);
    assert.equal(result.skippedLines, 11);
});
