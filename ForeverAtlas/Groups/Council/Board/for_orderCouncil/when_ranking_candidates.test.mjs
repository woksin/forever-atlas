import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import { test } from 'node:test';
import ts from 'typescript';

// The generated enums require transformation in Node's strip-only mode.
const enums = new Set(['LootClause', 'LootRole', 'LootTemplate', 'UnreservedLoot'].map(name => new URL(`../../../LootRules/${name}.ts`, import.meta.url).href));
const hook = registerHooks({ load(url, context, next) {
    if (!enums.has(url)) return next(url, context);
    const source = ts.transpileModule(readFileSync(new URL(url), 'utf8'), {
        compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 },
    }).outputText;
    return { format: 'module', source, shortCircuit: true };
} });
const { LootClause } = await import('../../../LootRules/LootClause.ts');
const { LootRole } = await import('../../../LootRules/LootRole.ts');
const { LootTemplate } = await import('../../../LootRules/LootTemplate.ts');
const { UnreservedLoot } = await import('../../../LootRules/UnreservedLoot.ts');
const { readCouncilItem } = await import('../councilDrops.ts');
const { councilPerspectives, orderCouncil } = await import('../councilOrder.ts');
hook.deregister();

const row = (memberId, fields = {}) => ({ status: { memberId, expired: false }, ...fields });
const groups = (ranked) => ranked.map(group => group.rows.map(candidate => candidate.status.memberId));

test('council honors criteria in order and ranks a negative reported upgrade ahead of an unknown one', () => {
    const board = { candidates: [row('unknown', { rank: 1 }), row('long', { rank: 1, delta: -2, horizon: 1 }),
        row('short', { rank: 1, delta: -2, horizon: 3 }), row('expired', { delta: 80, status: { memberId: 'expired', expired: true } })],
    rules: { template: LootTemplate.council, criteria: [LootClause.upgradeSize, LootClause.bestInSlot] } };
    assert.deepEqual(groups(orderCouncil(board, {})), [['long'], ['short'], ['unknown']]);
});

test('MS+1 ranks main-spec first, then the fewest wins in the reset period', () => {
    const board = { candidates: [row('off', { plusOne: 0 }), row('won', { plusOne: 2 }), row('unwon', { plusOne: 0 })],
        rules: { template: LootTemplate.mainSpecPlusOne } };
    assert.deepEqual(groups(orderCouncil(board, { off: { mainSpec: false }, won: { mainSpec: true }, unwon: { mainSpec: true } })),
        [['unwon'], ['won'], ['off']]);
});

test('soft reserve ties reservers and falls back to the agreed unreserved rule', () => {
    const board = { candidates: [row('off'), row('main'), row('reserve1'), row('reserve2')],
        rules: { template: LootTemplate.softReserve, unreserved: UnreservedLoot.mainSpecThenOffSpec } };
    const inputs = { off: { reserved: false, mainSpec: false }, main: { reserved: false, mainSpec: true },
        reserve1: { reserved: true }, reserve2: { reserved: true } };
    assert.deepEqual(groups(orderCouncil(board, inputs)), [['reserve1', 'reserve2'], ['main'], ['off']]);
});

test('priority uses the first matching seat or role for this item, not for another item', () => {
    const board = { itemId: 10, candidates: [row('both'), row('last'), row('seat')],
        rules: { template: LootTemplate.priorityList, priorities: [{ itemId: 12, order: [{ seat: 4 }] },
            { itemId: 10, order: [{ seat: 3, role: LootRole.none }, { seat: 0, role: LootRole.healer }] }] } };
    const inputs = { both: { seat: 4, role: LootRole.healer }, last: { seat: 0, role: LootRole.tank }, seat: { seat: 3, role: LootRole.tank } };
    assert.deepEqual(groups(orderCouncil(board, inputs)), [['seat'], ['both'], ['last']]);
});

test('missing session inputs leave a visible tie rather than skipping to a later criterion', () => {
    const board = { candidates: [row('a', { delta: -10 }), row('b', { delta: 20 })],
        rules: { template: LootTemplate.council, criteria: [LootClause.raidImpact, LootClause.upgradeSize] } };
    const ranked = orderCouncil(board, { a: { impact: 1 } });
    assert.deepEqual(groups(ranked), [['a', 'b']]);
    assert.equal(ranked[0].missing, 'impact');
});

test('each council criterion names its own leaders and lists unknown values without ranking them', () => {
    const board = { candidates: [row('axe', { rank: 1, horizon: 1, delta: 12, wins: [{}] }), row('upgrade', { rank: 3, horizon: 2, delta: 31, wins: [] }),
        row('unlisted', { wins: [] }), row('expired', { rank: 1, horizon: 1, delta: 90, wins: [], status: { memberId: 'expired', expired: true } })],
    rules: { template: LootTemplate.council, criteria: [LootClause.bestInSlot, LootClause.upgradeSize, LootClause.recentWins, LootClause.raidImpact] } };
    const ids = rows => rows.map(candidate => candidate.status.memberId);
    assert.deepEqual(councilPerspectives(board, {}).map(entry => [entry.clause, ids(entry.leaders), ids(entry.unknown)]), [
        [LootClause.bestInSlot, ['axe'], ['unlisted']],
        [LootClause.upgradeSize, ['upgrade'], ['unlisted']],
        [LootClause.recentWins, ['upgrade', 'unlisted'], []],
        [LootClause.raidImpact, [], ['axe', 'upgrade', 'unlisted']],
    ]);
});

test('an equal BiS rank is separated by horizon only when every leader has one', () => {
    const leaders = horizon => councilPerspectives({ candidates: [row('final', { rank: 1, horizon: 1 }), row('other', { rank: 1, horizon })],
        rules: { template: LootTemplate.council, criteria: [LootClause.bestInSlot] } }, {})[0].leaders.length;
    assert.equal(leaders(3), 1);
    assert.equal(leaders(undefined), 2);
});

test('item lookup accepts an item ID and Wowhead links, not other hosts or invalid IDs', () => {
    for (const text of ['19019', 'https://www.wowhead.com/classic/item=19019/example', 'https://wowhead.com/?item=19019']) {
        assert.equal(readCouncilItem(text), 19019);
    }
    for (const text of ['0', '-123', '2147483648', 'https://bad.example/?item=19019', 'https://www.wowhead.com@bad.example/?item=19019']) {
        assert.equal(readCouncilItem(text), undefined);
    }
});
