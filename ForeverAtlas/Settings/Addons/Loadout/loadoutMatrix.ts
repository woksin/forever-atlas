// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { AddonLoadoutReport } from './AddonLoadoutReport';

interface MatrixCharacter { id: string; name: string; main: boolean }
type State = 'enabled' | 'disabled' | 'notInstalled' | 'unknown';
const adapterNames = new Set(['questie', 'auctionator', 'tradeskillmaster', 'details']);
const keyOf = (name: string) => name.toLowerCase();

const observedCharacters = (report: AddonLoadoutReport, roster: readonly MatrixCharacter[]) => {
    const active = new Map(roster.map(character => [character.id, character]));
    return report.characters.flatMap(list => {
        const character = active.get(list.characterId.toString());
        return character ? [{ ...character, modifiedAt: list.modifiedAt, malformedLines: list.malformedLines,
            states: new Map(list.addons.map(addon => [keyOf(addon.addon), addon])) }] : [];
    });
};

type ObservedCharacter = ReturnType<typeof observedCharacters>[number];

const rowNames = (report: AddonLoadoutReport, characters: ObservedCharacter[], marked: readonly string[]) => {
    const names = new Map(marked.map(name => [keyOf(name), name]));
    for (const character of characters) {
        for (const [key, addon] of character.states) names.set(key, addon.addon);
    }
    for (const addon of report.installed) names.set(keyOf(addon.addon), addon.addon);
    return [...names.entries()].sort((a, b) => a[0].localeCompare(b[0]));
};

/** An absent entry in an installed add-on's list is not evidence that it is disabled. */
const observedState = (installed: boolean, enabled?: boolean): State => {
    if (!installed) return 'notInstalled';
    if (enabled === undefined) return 'unknown';
    return enabled ? 'enabled' : 'disabled';
};

interface AddonFlags { key: string; installed: boolean; mainUses: boolean; notWanted: boolean }

const cell = (character: ObservedCharacter, addon: AddonFlags) => {
    const state = observedState(addon.installed, character.states.get(addon.key)?.enabled);
    const alt = !character.main;
    return {
        characterId: character.id, state,
        missingFromAlt: alt && state === 'disabled' && addon.mainUses,
        unwantedOnAlt: alt && state === 'enabled' && addon.notWanted,
        adapterDisabled: alt && state === 'disabled' && adapterNames.has(addon.key),
    };
};

export const loadoutMatrix = (report: AddonLoadoutReport, roster: readonly MatrixCharacter[], marked: readonly string[]) => {
    const characters = observedCharacters(report, roster);
    const installed = new Map(report.installed.map(addon => [keyOf(addon.addon), addon]));
    const notWanted = new Set(marked.map(keyOf));
    const rows = rowNames(report, characters, marked).map(([key, name]) => {
        const addon = installed.get(key);
        const mainUses = addon !== undefined && characters.some(character => character.main && character.states.get(key)?.enabled === true);
        const flags = { key, installed: addon !== undefined, mainUses, notWanted: notWanted.has(key) };
        return { name, addon, notWanted: flags.notWanted, cells: characters.map(character => cell(character, flags)) };
    });
    return { characters, rows };
};
