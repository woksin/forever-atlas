// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CoverageCell } from './CoverageCell.ts';
import type { CoverageCharacter } from './CoverageCharacter.ts';
import type { CoverageColumn } from './CoverageColumn.ts';
import type { CoverageProfession } from './CoverageProfession.ts';

export const rarelyPlayedDays = 30;
const dayMs = 24 * 60 * 60 * 1000;

const visibleSkill = ({ isSkillKnown, skill, ...evidence }: CoverageProfession): CoverageCell => ({
    ...evidence,
    skill: isSkillKnown ? skill : undefined,
});

const duplicatePairsOf = (columns: readonly CoverageColumn[], characters: readonly CoverageCharacter[]) => {
    const groups = new Map<string, { professions: [CoverageColumn, CoverageColumn]; characters: CoverageCharacter[] }>();
    const primary = columns.filter(column => !column.isSecondary);
    for (const character of characters.filter(candidate => candidate.isAlt)) {
        const owned = new Set(character.professions.map(profession => profession.key));
        const matched = primary.filter(column => owned.has(column.key));
        if (matched.length !== 2) continue;
        const [first, second] = matched;
        const professions: [CoverageColumn, CoverageColumn] = [first, second];
        const pair = JSON.stringify([first.key, second.key]);
        const group = groups.get(pair) ?? { professions, characters: [] };
        group.characters.push(character);
        groups.set(pair, group);
    }
    return [...groups.values()].filter(group => group.characters.length > 1);
};

/** Summarizes reported coverage only; missing skill and missing play evidence are not zero or proof of absence. */
export const buildCoverage = (columns: readonly CoverageColumn[], characters: readonly CoverageCharacter[], now: Date) => {
    const holders = new Map(columns.map(column => [column.key, [] as CoverageCharacter[]]));
    const rows = characters.map(character => {
        const cells = new Map(character.professions.map(profession => [profession.key, visibleSkill(profession)]));
        for (const key of cells.keys()) holders.get(key)?.push(character);
        return { id: character.id, name: character.name, cells };
    });
    const cutoff = now.getTime() - rarelyPlayedDays * dayMs;
    const gaps = columns.filter(column => holders.get(column.key)?.length === 0);
    const rarelyPlayedOnly = columns.flatMap(profession => {
        const owners = holders.get(profession.key) ?? [];
        const owner = owners[0];
        if (owners.length !== 1 || !owner.isAlt) return [];
        const lastPlayedAt = owner.lastPlayedAt;
        return lastPlayedAt && lastPlayedAt.getTime() <= cutoff ? [{ profession, character: owner, lastPlayedAt }] : [];
    });
    return { columns, rows, gaps, rarelyPlayedOnly, duplicatePairs: duplicatePairsOf(columns, characters) };
};
