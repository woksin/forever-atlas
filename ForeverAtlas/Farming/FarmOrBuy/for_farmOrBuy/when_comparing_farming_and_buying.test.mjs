// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import test from 'node:test';
import ts from 'typescript';

// Node strips types but needs a transform for the verdict enum.
const verdictModule = new URL('../FarmOrBuyVerdict.ts', import.meta.url).href;
const hook = registerHooks({ load(url, context, next) {
    if (url !== verdictModule) return next(url, context);
    const source = ts.transpileModule(readFileSync(new URL(url), 'utf8'), {
        compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 },
    }).outputText;
    return { format: 'module', source, shortCircuit: true };
} });
const { planFarmOrBuy } = await import('../farmOrBuyInput.ts');
const { FarmOrBuyVerdict } = await import('../FarmOrBuyVerdict.ts');
hook.deregister();

const draft = { price: '1g', need: '5', useDropChance: false, rate: '1', chance: '20', minutes: '6', income: '1g' };
const plan = overrides => {
    const result = planFarmOrBuy({ ...draft, ...overrides });
    assert.equal(result.state, 'ready');
    return result.plan;
};

for (const [rate, verdict] of [
    ['0.9499', FarmOrBuyVerdict.Buy],
    ['0.95', FarmOrBuyVerdict.Similar],
    ['1.05', FarmOrBuyVerdict.Similar],
    ['1.0501', FarmOrBuyVerdict.Farm],
]) {
    test(`a rate of ${rate} relative to other income gives ${verdict}`, () => {
        assert.equal(plan({ rate }).comparison.verdict, verdict);
    });
}

test('without other income the plan gives farming value and buying cost but no comparison', () => {
    assert.deepEqual(plan({ income: '' }), { farmHours: 5, farmCopperPerHour: 10_000, buyCopper: 50_000 });
});

test('buying and farming take the same time at break-even', () => {
    assert.deepEqual(plan({ price: '2g', income: '4g', rate: '2' }), {
        farmHours: 2.5, farmCopperPerHour: 40_000, buyCopper: 100_000,
        comparison: { verdict: FarmOrBuyVerdict.Similar, incomeCopperPerHour: 40_000, farmAlternativeCopper: 100_000, buyHours: 2.5, breakEvenCopper: 20_000 },
    });
});

test('a 20% chance every six minutes has the same comparison as two items per hour', () => {
    const { luck: _luck, ...comparison } = plan({ useDropChance: true });
    assert.deepEqual(comparison, plan({ rate: '2' }));
});

test('luck estimates give time and tries for the first item, even when you need five', () => {
    assert.deepEqual(plan({ useDropChance: true }).luck, [
        { probability: 0.5, tries: 4, hours: 0.4, capped: false },
        { probability: 0.9, tries: 11, hours: 1.1, capped: false },
    ]);
    assert.deepEqual(plan({ useDropChance: true, chance: '0.000001' }).luck, [
        { probability: 0.5, tries: 1_000_000, hours: 100_000, capped: true },
        { probability: 0.9, tries: 1_000_000, hours: 100_000, capped: true },
    ]);
});

test('a decimal comma and point read the same in money and decimal fields', () => {
    assert.deepEqual(plan({ price: '1,2g 20s', rate: ',5', income: '1,5g' }), plan({ price: '1.4g', rate: '0.5', income: '1.5g' }));
    assert.deepEqual(plan({ useDropChance: true, chance: '20,5', minutes: '6,5' }), plan({ useDropChance: true, chance: '20.5', minutes: '6.5' }));
});

test('an unreadable or out-of-range field withholds the plan and names that field', () => {
    for (const [field, values, useDropChance] of [
        ['price', ['not gold', '0g', '1 2g'], false],
        ['need', ['0', '1.5', '10001'], false],
        ['rate', ['0', '100001', '1e2'], false],
        ['chance', ['0', '100.1'], true],
        ['minutes', ['-1', '0', '600.1'], true],
        ['income', ['not gold', '0g'], false],
    ]) {
        for (const value of values) {
            assert.deepEqual(planFarmOrBuy({ ...draft, useDropChance, [field]: value }), { state: 'invalid', fields: [field] }, `${field}: ${value}`);
        }
    }
});

test('the hidden mode cannot invalidate the plan', () => {
    assert.deepEqual(plan({ chance: 'wrong', minutes: 'wrong' }), plan({}));
    assert.deepEqual(plan({ useDropChance: true, rate: 'wrong' }), plan({ useDropChance: true }));
});

test('a blank required field gives an empty state, not an error', () => {
    for (const [field, useDropChance] of [['price', false], ['need', false], ['rate', false], ['chance', true], ['minutes', true]]) {
        assert.deepEqual(planFarmOrBuy({ ...draft, useDropChance, [field]: ' ' }), { state: 'empty' }, field);
    }
});
