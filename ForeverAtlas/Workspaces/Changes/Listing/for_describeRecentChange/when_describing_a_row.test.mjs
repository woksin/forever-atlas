import assert from 'node:assert/strict';
import test from 'node:test';
import { describeRecentChange, mergeRecentChangeDescriptions } from '../describeRecentChange.ts';

const descriptions = mergeRecentChangeDescriptions({
    '../b/History/recentChange.ts': { recentChangeDescriptions: { 'slice.changed': locale => `second ${locale}` } },
    '../a/History/recentChange.ts': { recentChangeDescriptions: { 'slice.changed': locale => `first ${locale}`, 'slice.other': () => 'other' } },
    '../c/History/recentChange.ts': {},
});

for (const [change, expected] of [
    [undefined, 'legacy'],
    [null, 'legacy'],
    ['unknown.key', 'legacy'],
    ['slice.other', 'other'],
    ['slice.changed', 'first nb'],
]) {
    test(`a row with change ${change} is described as ${expected}`, () => {
        assert.equal(describeRecentChange({ change }, descriptions, 'nb', () => 'legacy'), expected);
    });
}

test('a row without a change key never reads the descriptions', () => {
    const throwing = { get 'slice.changed'() { throw new Error('read'); } };
    assert.equal(describeRecentChange({}, throwing, 'en', () => 'legacy'), 'legacy');
});
