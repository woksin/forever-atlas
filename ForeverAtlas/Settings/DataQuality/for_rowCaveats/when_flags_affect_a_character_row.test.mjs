import assert from 'node:assert/strict';
import test from 'node:test';
import { characterCaveats } from '../rowCaveats.ts';

const issue = (characterId, caveat) => ({ id: `${caveat}:${characterId}`, subject: { characterId, caveat } });

test('only flags about the row character show, most severe first and capped at two', () => {
    const issues = [issue('a', 'unknownIds'), issue('b', 'unmapped'), issue('a', 'staleSection'), issue('a', 'missingSection')];

    assert.deepEqual(characterCaveats(issues, 'a'), ['missingSection', 'staleSection']);
});

test('repeated flags collapse to one caveat and unrelated issues add none', () => {
    const issues = [issue('a', 'staleSection'), issue('a', 'staleSection'), { id: 'adapter:x' }];

    assert.deepEqual(characterCaveats(issues, 'a'), ['staleSection']);
    assert.deepEqual(characterCaveats(issues, 'c'), []);
});
