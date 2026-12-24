// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The views of the Progression page, in tab order. A view about one character follows the character picker. */
export const progressionTabs = [
    { key: 'hub', perCharacter: false },
    { key: 'gear', perCharacter: true },
    { key: 'itemSets', perCharacter: false },
    { key: 'upgrades', perCharacter: true },
    { key: 'leveling', perCharacter: true },
    { key: 'quests', perCharacter: true },
    { key: 'questOverlap', perCharacter: false },
    { key: 'reputation', perCharacter: true },
    { key: 'raids', perCharacter: false },
    { key: 'sightings', perCharacter: false },
    { key: 'hunterPets', perCharacter: false },
    { key: 'talentBuilds', perCharacter: false },
    { key: 'recaps', perCharacter: false },
    { key: 'training', perCharacter: true },
    { key: 'forever', perCharacter: true },
    { key: 'pvp', perCharacter: false },
] as const;

export type ProgressionTab = typeof progressionTabs[number];

/** The sections of the Progression page. The section is derived from `tab`; a section opens on its first view. */
export const progressionSections = [
    { key: 'roster', first: 'hub' },
    { key: 'character', first: 'gear' },
] as const;

export const progressionTab = (value: string | null): ProgressionTab => progressionTabs.find(tab => tab.key === value) ?? progressionTabs[0];

export const sectionOf = (tab: ProgressionTab): typeof progressionSections[number]['key'] => tab.perCharacter ? 'character' : 'roster';

/** The views offered beside the open one: its own section, with Hunter pets only for a roster with a hunter or when it is the open view. */
export const tabsBeside = (open: ProgressionTab, classes: readonly (string | null | undefined)[]): ProgressionTab[] => {
    const hasHunter = classes.some(name => name?.toLowerCase() === 'hunter');
    return progressionTabs.filter(tab => tab.perCharacter === open.perCharacter && (tab.key !== 'hunterPets' || hasHunter || open.key === 'hunterPets'));
};
