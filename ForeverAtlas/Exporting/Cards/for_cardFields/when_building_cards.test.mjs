// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import { test } from 'node:test';
import typescript from 'typescript';

// Node only strips types, so it cannot load the generated enums directly.
const featIdModule = '../../../Recap/Feats/FeatId.ts';
const medalModule = '../../../Recap/Feats/FeatMedal.ts';
const outcomeModule = '../../../Recap/WeeklyReview/Comparison/WeekBlockOutcome.ts';
const enumModules = new Set([featIdModule, medalModule, outcomeModule].map(path => new URL(path, import.meta.url).href));
const hook = registerHooks({ load(url, context, next) {
    if (!enumModules.has(url)) return next(url, context);
    const { ESNext } = typescript.ModuleKind;
    const source = typescript.transpile(readFileSync(new URL(url), 'utf8'), { module: ESNext, target: typescript.ScriptTarget.ESNext });
    return { format: 'module', source, shortCircuit: true };
} });
const { FeatId } = await import(featIdModule);
const { FeatMedal } = await import(medalModule);
const { WeekBlockOutcome } = await import(outcomeModule);
const { buildCardFields } = await import('../cardFields.ts');
hook.deregister();

const workspaceId = 'a2e36efb-80f7-4aaa-99dd-960d19846437';
const id = '4bb5ba94-eeac-4c69-b9d0-3e323f5b0619';
const otherWorkspace = '2e52168a-c71e-430f-8f63-3156e8939db3';
const date = new Date('2026-12-14T15:00:00Z');
const privateText = { workspaceLabel: 'Private workspace', notes: 'Private note', guildName: 'Private guild', name: 'UntrustedCharacter' };
const own = { id, workspaceId, name: 'OwnCharacter' };
const retired = { id: 'retired', workspaceId, name: 'RetiredCharacter', retiredAt: date };
const archived = { id: 'archived', workspaceId, name: 'ArchivedCharacter', archivedAt: date };
const linked = { id: 'linked', workspaceId, name: 'LinkedCharacter', isLinkedAlias: true };
const foreign = { id: 'foreign', workspaceId: otherWorkspace, name: 'OtherWorkspaceCharacter' };
const demo = { id: 'demo', workspaceId, name: 'DemoCharacter', isDemo: true };
const roster = [retired, archived, linked, foreign, own, demo];
const tier = { ...privateText, medal: FeatMedal.silver, characterId: id, earnedAt: date, target: 120 };
const feat = { ...privateText, id: FeatId.sale, progress: 144, tiers: [tier] };
const character = {
    ...privateText, id, workspaceId, class: 'MAGE', level: 60, currency: { copper: 123456, source: privateText.notes },
    professions: { skills: [
        { ...privateText, professionKey: 'Alchemy', skill: 275, maxSkill: 300, knownRecipeIds: [123] },
        { professionKey: privateText.guildName, skill: 275 },
    ] },
};
const characterSource = {
    kind: 'character', character, played: { ...privateText, id, workspaceId, snapshots: [{ totalPlayedSeconds: 180000 }] },
    feats: [feat, { id: FeatId.zones, tiers: [{ medal: FeatMedal.gold, characterId: foreign.id, earnedAt: date }] }],
};
const week = {
    ...privateText, kind: 'week', start: '2026-12-14', end: '2026-12-20', netCopper: -123456, isDemo: false,
    comparison: { available: true, blocks: [{ block: { ...privateText }, outcome: WeekBlockOutcome.hit }],
        activities: roster.map(row => ({ ...privateText, characterId: row.id, label: privateText.notes })) },
};
const level = { kind: 'best', best: { type: 'level', row: { ...privateText, at: date, characterId: id, level: 10, playedSeconds: 3300 } }, isDemo: false };
const goldBests = [
    [{ kind: 'best', best: { type: 'sale', row: { ...privateText, at: date, copper: 210000, ledgerKey: id } }, isDemo: false }, 210000],
    [{ kind: 'best', best: { type: 'farm', row: { ...privateText, at: date, copperPerHour: 420000, sessionId: id } }, isDemo: false }, 420000],
    [{ kind: 'best', best: { type: 'week', row: { ...privateText, at: date, netCopper: 490000, weekStart: week.start } }, isDemo: false }, 490000],
];
const featSource = { kind: 'feat', feat, tier, isDemo: false };

const build = (source, options) => buildCardFields(workspaceId, roster, source, options);

test('defaults exclude private text, names, identifiers and gold across card kinds', () => {
    const excluded = [...Object.values(privateText), ...roster.map(row => row.name), workspaceId, otherWorkspace, id];
    for (const source of [characterSource, week, level, ...goldBests.map(([source]) => source), featSource]) {
        const serialized = JSON.stringify(build(source));
        for (const value of excluded) assert.ok(!serialized.includes(value), `${source.kind} exposed ${value}`);
        assert.ok(!Object.hasOwn(build(source), 'copper'));
        assert.ok(!Object.hasOwn(build(source), 'goldThreshold'));
    }
});

test('the name opt-in resolves only active own roster entries, never model text or foreign, inactive or demo names', () => {
    const options = { includeNames: true };
    assert.deepEqual(build(week, options).characters, ['OwnCharacter', '#2']);
    for (const source of [characterSource, level, featSource]) assert.equal(build(source, options).character, 'OwnCharacter');
    for (const row of [retired, archived, linked, foreign]) {
        assert.equal(build({ ...featSource, tier: { ...tier, characterId: row.id } }, options).character, undefined);
    }
    for (const name of ['Name <invalid>', 'Name\n']) {
        assert.equal(buildCardFields(workspaceId, [{ ...own, name }], featSource, options).character, '#1');
    }
});

test('the gold opt-in adds only each kind’s approved amount without enabling names', () => {
    const options = { includeGold: true };
    assert.deepEqual(build(characterSource, options), { ...build(characterSource), copper: 123456 });
    assert.deepEqual(build(week, options), { ...build(week), copper: -123456 });
    for (const [source, copper] of goldBests) assert.deepEqual(build(source, options), { ...build(source), copper });
    assert.deepEqual(build(featSource, options), { ...build(featSource), goldThreshold: 120 });
    assert.deepEqual(build(level, options), build(level));
    assert.deepEqual(build({ ...featSource, feat: { ...feat, id: FeatId.zones } }, options), { ...build(featSource), feat: 'zones' });
});

test('a character card allows only profile fields and character-earned medals, or labelled workspace medals when none match', () => {
    const expected = {
        kind: 'character', demo: false, character: '#1', characterClass: 'Mage', level: 60,
        professions: [{ profession: 'Alchemy', skill: 275, maxSkill: 300 }], playedSeconds: 180000,
        topFeats: { scope: 'character', entries: [{ feat: 'sale', medal: 'silver' }] },
    };
    assert.deepEqual(build(characterSource), expected);
    assert.deepEqual(build({ ...characterSource, feats: characterSource.feats.slice(1) }), {
        ...expected, topFeats: { scope: 'workspace', entries: [{ feat: 'zones', medal: 'gold' }] },
    });
});

test('a week card allows only the dates, structured counts and aliases', () => {
    assert.deepEqual(build(week), {
        kind: 'week', demo: false, start: '2026-12-14', end: '2026-12-20',
        recordedActivities: 6, plannedBlocks: 1, matchedBlocks: 1, characters: ['#1', '#2'],
    });
});

test('a best card allows only record type, date and the level-specific fields by default', () => {
    assert.deepEqual(build(level), { kind: 'best', demo: false, record: 'level', date: '2026-12-14', character: '#1', level: 10, playedSeconds: 3300 });
    for (const [source] of goldBests) {
        assert.deepEqual(build(source), { kind: 'best', demo: false, record: source.best.type, date: '2026-12-14' });
    }
});

test('a feat card allows only the feat and medal labels, earned date and alias by default', () => {
    assert.deepEqual(build(featSource), { kind: 'feat', demo: false, feat: 'sale', medal: 'silver', earnedDate: '2026-12-14', character: '#1' });
});

test('each Wrapped slide allows only its own counts and an eligible character label, even with gold opted in', () => {
    const counts = { ...privateText, levels: 3, highestLevel: 37, zones: 4, bosses: 6, deaths: 7, farms: 8, ledgerEntries: 9,
        goals: 10, feats: 11, copper: 500000, minimumCopper: -3000, maximumCopper: 24000, copperPerHour: 18000 };
    const slides = {
        levels: { levels: 3, highestLevel: 37 }, exploration: { zones: 4 }, encounters: { bosses: 6, deaths: 7 },
        farming: { farms: 8 }, ledger: { ledgerEntries: 9 }, milestones: { goals: 10, feats: 11 },
    };
    for (const [slide, fields] of Object.entries(slides)) {
        const source = { ...privateText, kind: 'wrapped', slide, characterId: id, counts };
        const expected = { kind: 'wrapped', demo: false, slide, ...fields };
        const options = { includeGold: true, includeNames: true };
        assert.deepEqual(build(source), { ...expected, character: '#1' });
        assert.deepEqual(build(source, options), { ...expected, character: own.name });
        for (const row of [retired, archived, linked, foreign]) {
            assert.deepEqual(build({ ...source, characterId: row.id }, options), expected);
        }
        assert.deepEqual(build({ ...source, characterId: demo.id }, options), { ...expected, character: '#2' });
    }
});
