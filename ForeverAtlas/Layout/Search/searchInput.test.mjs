import assert from 'node:assert/strict';
import test from 'node:test';
import { searchInput } from './searchInput.ts';

for (const prefix of ['note', 'Notat']) {
    test(`${prefix}: searches notes without including the prefix in the query`, () => {
        const { scope, term, boundedTerm } = searchInput(`${prefix}:  fire resist `);
        assert.equal(scope, 'note');
        assert.equal(term, 'fire resist');
        assert.equal(boundedTerm, 'fire resist');
    });
}
