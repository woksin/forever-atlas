import assert from 'node:assert/strict';
import test from 'node:test';
import { resolveRuleHelp } from '../resolveRuleHelp.ts';

const fact = (id, status, key, verifiedAt) => ({ id, status, subjects: [{ key }], verifiedAt });

test('a rule without a confirming fact is unverified', () => {
    const facts = [
        fact('a', 0, 'rule:resets', '2026-01-01T00:00:00Z'),
        fact('b', 1, 'rule:mail-return-time', '2026-01-01T00:00:00Z'),
        fact('c', 1, 'rule:resets', null),
    ];
    assert.deepEqual(resolveRuleHelp('resets', facts), { verified: false });
    assert.deepEqual(resolveRuleHelp('resets', undefined), { verified: false });
});

test('the most recently verified confirming fact decides the date and link', () => {
    const facts = [fact('old', 1, 'rule:resets', '2026-01-01T00:00:00Z'), fact('new', 2, 'rule:resets', '2026-03-01T00:00:00Z')];
    const status = resolveRuleHelp('resets', facts);
    assert.equal(status.verified, true);
    assert.equal(status.factId, 'new');
    assert.equal(status.checkedAt.toISOString(), '2026-03-01T00:00:00.000Z');
});
