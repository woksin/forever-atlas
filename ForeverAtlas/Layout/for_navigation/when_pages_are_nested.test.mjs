// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { registerHooks } from 'node:module';
import { test } from 'node:test';
import ts from 'typescript';

// Node's strip-only mode cannot run enums. Transform only the one the catalog uses.
const navGroup = new URL('../NavGroup.ts', import.meta.url).href;
const hook = registerHooks({ load(url, context, next) {
    if (url !== navGroup) return next(url, context);
    const source = ts.transpileModule(readFileSync(new URL(url), 'utf8'), {
        compilerOptions: { module: ts.ModuleKind.ESNext, target: ts.ScriptTarget.ES2020 },
    }).outputText;
    return { format: 'module', source, shortCircuit: true };
} });
const { navigationItems, pageAt, rowPathAt, shippedNavigationItems, topLevelNavigationItems } = await import('../navigation.ts');
hook.deregister();

const topLevel = topLevelNavigationItems.map(item => item.path);

for (const [path, parent] of [
    ['/groups/loot-rules', '/groups'],
    ['/groups/council', '/groups'],
    ['/groups/splits', '/groups'],
    ['/groups/supply-drive', '/groups'],
    ['/groups/pick-a-night', '/groups'],
    ['/groups/members', '/groups'],
    ['/groups/tonights-dungeon', '/groups'],
    ['/groups/fair-draw', '/groups'],
    ['/groups/keep-or-pass', '/groups'],
    ['/groups/loot-rehearsal', '/groups'],
    ['/groups/raid-jobs', '/groups'],
    ['/groups/fair-bench', '/groups'],
    ['/groups/settle-up', '/groups'],
    ['/groups/bingo', '/groups'],
    ['/inventory/storage', '/inventory'],
    ['/agenda/week', '/agenda'],
    ['/agenda/lockouts', '/agenda'],
    ['/agenda/events', '/agenda'],
    ['/agenda/repeatables', '/agenda'],
    ['/agenda/be-ready', '/agenda'],
    ['/agenda/one-more-run', '/agenda'],
    ['/farming/farm-or-buy', '/farming'],
    ['/raid-prep', '/groups'],
    ['/guide', '/goals'],
    ['/alerts', '/today'],
    ['/economy/coach', '/ledger'],
    ['/professions', '/workshop'],
    ['/workshop/craft-for-a-player', '/workshop'],
    ['/settings/data-quality', '/settings'],
]) {
    test(`${path} is reached through ${parent} and stays searchable`, () => {
        assert.equal(shippedNavigationItems.find(item => item.path === path)?.parent, parent);
        assert.ok(!topLevel.includes(path));
    });
}

test('the sidebar has fifteen rows', () => assert.equal(topLevel.length, 15));

for (const [address, row] of [
    ['/settings', '/settings'],
    ['/settings/data-quality', '/settings'],
    ['/settings/storage', '/settings'],
    ['/economy/coach', '/ledger'],
    ['/ledger', '/ledger'],
    ['/alerts/', '/today'],
    ['/workshop/plans/1', '/workshop'],
    ['/workshop/craft-for-a-player', '/workshop'],
    ['/farming', '/farming'],
    ['/farming/farm-or-buy', '/farming'],
]) {
    test(`${address} highlights the ${row} row`, () => assert.equal(rowPathAt(address), row));
}

for (const [address, tab] of [
    ['/workshop/craft-for-a-player', '/workshop/craft-for-a-player'],
    ['/workshop/plans/1', '/workshop'],
]) {
    test(`${address} matches the ${tab} tab`, () => assert.equal(pageAt(address)?.path, tab));
}

test('every nested page has a top-level parent', () => {
    for (const { path, parent } of navigationItems.filter(item => item.parent)) assert.ok(topLevel.includes(parent), path);
});

test('no two pages share a label in the palette', () => {
    const labels = shippedNavigationItems.map(item => item.label);
    assert.equal(new Set(labels).size, labels.length);
});
