import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import { test } from 'node:test';
import ts from 'typescript';

// The generated enum requires transformation in Node's strip-only mode.
const lootClause = new URL('../LootClause.ts', import.meta.url).href;
const hook = registerHooks({ load(url, context, next) {
    if (url !== lootClause) return next(url, context);
    const source = ts.transpileModule(readFileSync(new URL(url), 'utf8'), {
        compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 },
    }).outputText;
    return { format: 'module', source, shortCircuit: true };
} });
const { LootClause } = await import('../LootClause.ts');
const { lootNightSummary } = await import('../lootNightSummary.ts');
hook.deregister();

const award = (itemId, winner, clause, date) => ({ raidLabel: 'Private night', reason: 'Private reason',
    decision: { source: 0, award: { itemId, winner, clause, date: new Date(date), candidates: ['Candidate Cid'] } } });
const awards = [
    award(4306, 'Sella', LootClause.unspecified, '2026-12-12T00:00:00Z'),
    award(19019, 'Brannoc', LootClause.mainSpec, '2026-12-12T00:00:00Z'),
];
const itemNames = new Map([[19019, 'Invented Blade']]);
const winner = row => row.decision.award.winner;

test('lists awards oldest first with winner and rule, an ID for an unnamed item, and a missing rule', () => {
    assert.equal(lootNightSummary({ awards, language: 'en', itemNames, winner }),
        'Loot awards, December 12, 2026\n- Invented Blade: Brannoc (Main-spec)\n- Item #4306: Sella (no loot rule recorded)');
    assert.equal(lootNightSummary({ awards, language: 'nb', itemNames, winner }),
        'Tildelt bytte, 12. desember 2026\n- Invented Blade: Brannoc (Hovedspesialisering)\n- Gjenstand #4306: Sella (ingen bytteregel registrert)');
});

test('leaves out winners and the raid label unless they are passed, and never holds the reason or candidates', () => {
    const bare = lootNightSummary({ awards, language: 'en', itemNames });
    assert.equal(bare, 'Loot awards, December 12, 2026\n- Invented Blade (Main-spec)\n- Item #4306 (no loot rule recorded)');
    const full = lootNightSummary({ awards, language: 'en', itemNames, winner, raidLabel: 'Private night' });
    assert.match(full, /^Loot awards, Private night, December 12, 2026\n/);
    assert.doesNotMatch(full, /reason|Candidate/);
});

test('shows the first and last day when a raid has awards on several days', () => {
    const late = award(4306, 'Sella', LootClause.offSpec, '2026-12-13T00:00:00Z');
    assert.match(lootNightSummary({ awards: [late, ...awards], language: 'en', itemNames }), /^Loot awards, December 12, 2026 – December 13, 2026\n/);
});
