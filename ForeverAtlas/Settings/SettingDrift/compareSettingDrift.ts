// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterSettingCache, SettingDriftReport } from './SettingDriftReport';

interface RosterCharacter { id: string; name: string; main: boolean }

export const settingDriftPairs = (report: SettingDriftReport, roster: readonly RosterCharacter[]) => {
    const observed = new Map(report.characters.map(reading => [reading.characterId.toString(), reading]));
    const mapped = roster.flatMap(character => {
        const caches = observed.get(character.id);
        return caches ? [{ ...character, caches }] : [];
    });
    const mains = mapped.filter(character => character.main);
    return mapped.filter(character => !character.main).flatMap(alt =>
        mains.map(main => ({ id: `${alt.id}:${main.id}`, alt, main })));
};

type Kind = 'bindings' | 'settings';
export type SettingDriftPair = ReturnType<typeof settingDriftPairs>[number];

const compareCaches = (kind: Kind, alt?: CharacterSettingCache | null, main?: CharacterSettingCache | null) => {
    if (!alt || !main) return [];
    const mainEntries = new Map(main.entries.map(entry => [entry.name, entry.value]));
    // A missing entry is not proof of a default setting or an unbound key.
    return alt.entries.flatMap(({ name, value }) => {
        const mainValue = mainEntries.get(name);
        return mainValue === undefined || mainValue === value ? [] : [{
            kind, name, altValue: value, mainValue, altModifiedAt: alt.modifiedAt, mainModifiedAt: main.modifiedAt,
        }];
    });
};

export const compareSettingDrift = ({ alt, main }: SettingDriftPair) => [
    ...compareCaches('bindings', alt.caches.bindings, main.caches.bindings),
    ...compareCaches('settings', alt.caches.settings, main.caches.settings),
];
