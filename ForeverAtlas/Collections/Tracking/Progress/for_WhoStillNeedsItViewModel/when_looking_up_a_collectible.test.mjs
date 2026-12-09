import assert from 'node:assert/strict';
import test from 'node:test';
import { WhoStillNeedsItViewModel } from '../WhoStillNeedsItViewModel.ts';

const catalog = { knownCollectibles: [{ id: 7, kind: 'mounts', name: 'Mount' }] };

test('live rows can hide and restore the lookup without mixing character scopes', () => {
    const lookup = new WhoStillNeedsItViewModel();
    const classic = { characterId: 'classic-character', ruleset: 'classic' };
    const seasonal = { characterId: 'seasonal-character', ruleset: 'seasonal' };
    const scopedCatalog = { ...catalog, ruleset: 'seasonal' };
    lookup.selectRuleset('seasonal');
    lookup.selectItem(7);

    const unavailable = lookup.lookup([classic]);
    const available = lookup.lookup([classic, seasonal, scopedCatalog]);

    assert.equal(unavailable.activeRuleset, 'classic');
    assert.equal(unavailable.selected, null);
    assert.equal(available.activeRuleset, 'seasonal');
    assert.equal(available.selected?.id, 7);
    assert.deepEqual(available.characters.map(character => character.characterId), [seasonal.characterId]);
});

test('explicit scope choices clear the lookup but keep the partial-evidence assumption', () => {
    const lookup = new WhoStillNeedsItViewModel();
    const rows = [{ knownCollectibles: [...catalog.knownCollectibles, { id: 7, kind: 'companions', name: 'Pet' }] }];
    lookup.setAssumeMissing(true);
    lookup.selectItem(7);
    lookup.selectKind('companions');
    const afterKindChange = lookup.lookup(rows);

    lookup.selectItem(7);
    lookup.selectRuleset('seasonal');
    const afterRulesetChange = lookup.lookup([...rows, { characterId: 'seasonal-character', ruleset: 'seasonal' }]);

    assert.equal(afterKindChange.options[0]?.id, 7);
    assert.equal(afterKindChange.selected, null);
    assert.equal(afterRulesetChange.options[0]?.id, 7);
    assert.equal(afterRulesetChange.selected, null);
    assert.equal(lookup.assumeMissing, true);
});

test('only a dated partial observation becomes assumed missing', () => {
    const lookup = new WhoStillNeedsItViewModel();
    const observedAt = new Date('2026-01-01T12:00:00Z');
    const rows = [catalog, ...[
        { ids: [7], isComplete: false, observedAt },
        { ids: [], isComplete: true },
        { ids: [], isComplete: true, observedAt },
        { ids: [], isComplete: false, observedAt },
    ].map((evidence, index) => ({
        characterId: `character-${index}`,
        collectibleEvidence: [{ kind: 'mounts', ...evidence }],
    }))];
    lookup.selectItem(7);
    const states = () => lookup.lookup(rows).characters.map(({ state, observedAt }) => [state, observedAt]);
    const withoutAssumption = states();

    lookup.setAssumeMissing(true);

    assert.deepEqual(withoutAssumption, [['observed', observedAt], ['unknown', undefined], ['missing', observedAt], ['partial', observedAt]]);
    assert.deepEqual(states(), [['observed', observedAt], ['unknown', undefined], ['missing', observedAt], ['assumedMissing', observedAt]]);
});
