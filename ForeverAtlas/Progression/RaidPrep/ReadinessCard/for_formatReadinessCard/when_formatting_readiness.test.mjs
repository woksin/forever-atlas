import assert from 'node:assert/strict';
import test from 'node:test';
import { formatReadinessCard } from '../formatReadinessCard.ts';

const unobserved = { characterName: 'Myra', consumables: [], attunements: [] };

test('unobserved fields stay unknown', () => {
    const value = formatReadinessCard(unobserved);

    assert.equal(value.match(/\bunknown\b/g)?.length, 4);
    assert.doesNotMatch(value, /\b(?:0|free|complete)\b/);
});

test('known inventory distinguishes confirmed zero from incomplete evidence', () => {
    const consumables = [{ itemIds: [13452], planned: 4 }];
    const completeEmpty = { complete: true, items: [] };
    assert.match(formatReadinessCard({ ...unobserved, consumables, bags: completeEmpty, bank: completeEmpty }), /\b0 held\b/);
    assert.match(formatReadinessCard({ ...unobserved, consumables, bags: completeEmpty }), /\bunknown held\b/);
    const partial = { complete: false, items: [{ itemId: 13452, quantity: 2 }] };
    assert.match(formatReadinessCard({ ...unobserved, consumables, bank: partial }), /\bat least 2 held\b/);
});

test('the shareable text includes only allowlisted facts', () => {
    const fixture = {
        characterName: 'Myra',
        characterId: 'character-567',
        workspaceId: 'workspace-123',
        accountId: 'account-456',
        otherPlayerName: 'Otherraider',
        consumables: [{ itemIds: [13452, 8951], planned: 4, itemName: 'Otherraider supplies' }],
        bags: { complete: true, items: [{ itemId: 13452, quantity: 2 }] },
        bank: { complete: true, items: [{ itemId: 8951, quantity: 1 }] },
        durability: 78,
        locked: false,
        attunements: [{ catalogName: 'Molten Core', complete: true, note: 'Otherraider helped' }],
    };
    const value = formatReadinessCard(fixture);

    for (const forbidden of [fixture.workspaceId, fixture.accountId, fixture.characterId, fixture.otherPlayerName]) {
        assert.ok(!value.includes(forbidden));
    }
    assert.match(value, /\bMyra\b/);
    assert.match(value, /\b4 planned, 3 held\b/);
    assert.match(value, /\b78%/);
    assert.match(value, /\bfree\b/);
    assert.match(value, /\bMolten Core: complete\b/);
});
