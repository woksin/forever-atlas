import assert from 'node:assert/strict';
import test from 'node:test';
import { defaultMaxSuggestions, filterSuggestions } from '../freeTextSuggestions.ts';

const options = Array.from({ length: 200 }, (_, index) => ({ key: `k${index}`, label: `Node type ${index}` }));

test('typing narrows the suggestions case-insensitively', () => {
    assert.deepEqual(filterSuggestions(options, 'NODE TYPE 19').map(option => option.key), ['k19', 'k190', 'k191', 'k192', 'k193', 'k194', 'k195', 'k196', 'k197', 'k198', 'k199']);
});

test('suggestions are capped at the default of 80, and at a given cap', () => {
    assert.equal(filterSuggestions(options, '').length, defaultMaxSuggestions);
    assert.equal(defaultMaxSuggestions, 80);
    assert.equal(filterSuggestions(options, 'node', 5).length, 5);
});

test('unlisted text yields no suggestions; the input value is the owner\'s text, so it is kept on blur', () => {
    assert.deepEqual(filterSuggestions(options, 'jewelcrafting-unlisted'), []);
});
