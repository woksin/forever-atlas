import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import { test } from 'node:test';
import ts from 'typescript';

// The generated enums require transformation in Node's strip-only mode.
const enums = new Set(['LootClause', 'LootReset', 'LootRole', 'LootTemplate', 'UnreservedLoot'].map(name => new URL(`../${name}.ts`, import.meta.url).href));
const hook = registerHooks({ load(url, context, next) {
    if (!enums.has(url)) return next(url, context);
    const source = ts.transpileModule(readFileSync(new URL(url), 'utf8'), {
        compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 },
    }).outputText;
    return { format: 'module', source, shortCircuit: true };
} });
const { LootClause } = await import('../LootClause.ts');
const { LootReset } = await import('../LootReset.ts');
const { LootRole } = await import('../LootRole.ts');
const { LootTemplate } = await import('../LootTemplate.ts');
const { UnreservedLoot } = await import('../UnreservedLoot.ts');
const { formatLootRules } = await import('../lootRulesCard.ts');
hook.deregister();

for (const [name, terms, en, nb] of [
    ['council', { template: LootTemplate.council, criteria: [LootClause.upgradeSize, LootClause.recentWins] },
        'Loot council: upgrade size → recent wins', 'Bytteråd: oppgraderingens størrelse → nylige gevinster'],
    ['MS+1 per raid', { template: LootTemplate.mainSpecPlusOne, reset: LootReset.perRaid },
        'MS+1: Main-spec before off-spec; +1 per win. Reset each raid.',
        'MS+1: Hovedspesialisering før sidespesialisering; +1 per gevinst. Nullstilles for hvert raid.'],
    ['soft reserve', { template: LootTemplate.softReserve, reserves: 2, unreserved: UnreservedLoot.openRoll },
        'Soft reserve: 2 per person. Roll to break ties. Unreserved drops: open roll.',
        'Myk reservering: 2 per person. Likhet avgjøres med terningkast. Bytte uten reservering: åpent terningkast.'],
    ['priority list', { template: LootTemplate.priorityList, priorities: [{ itemId: 19019,
        order: [{ seat: 2, role: LootRole.none }, { seat: 0, role: LootRole.damage }] }] },
    'Priority list (first eligible wins):\nItem 19019: Seat 2 → Damage',
    'Prioritetsliste (den første som kan bruke gjenstanden, vinner):\nGjenstand 19019: Plass 2 → Skade'],
]) {
    test(`${name} rules carry the same terms in English and Norwegian`, () => {
        assert.equal(formatLootRules(terms, 'en'), en);
        assert.equal(formatLootRules(terms, 'nb'), nb);
    });
}
