// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { MatrixProfession, ProfessionMatrix } from '../Overview/Overview';
import type { KnownRecipeObservation } from '../../Recipes/Observing';
import type { SecondarySkills } from '../../Secondary/Overview';
import type { CharacterPlayedTimeRow } from '../../../Progression/Leveling/PlayedTime';
import type { CoverageCharacter } from './CoverageCharacter';
import type { CoverageColumn } from './CoverageColumn';
import type { CoverageProfession } from './CoverageProfession';

const withoutLegacyPrefix = (key: string) => key.replace(/^legacy:/, '');
const recipeGroup = (characterId: string, key: string) => JSON.stringify([characterId, key]);

const recipeIdentity = ({ recipeId, name }: KnownRecipeObservation['recipe']) =>
    recipeId == null ? `name:${name?.trim().toUpperCase()}` : `id:${recipeId}`;

const listedRecipeCounts = (recipes: readonly KnownRecipeObservation[], keyOf: (key: string) => string) => {
    const groups = new Map<string, Set<string>>();
    for (const recipe of recipes) {
        const key = recipeGroup(recipe.characterId.toString(), keyOf(recipe.professionKey));
        const listed = groups.get(key) ?? new Set<string>();
        listed.add(recipeIdentity(recipe.recipe));
        groups.set(key, listed);
    }
    return groups;
};

const isBetterSkill = (candidate: Pick<CoverageProfession, 'isSkillKnown' | 'recordedAt'>, current: CoverageProfession) =>
    candidate.isSkillKnown === current.isSkillKnown
        ? (candidate.recordedAt?.getTime() ?? 0) > (current.recordedAt?.getTime() ?? 0)
        : candidate.isSkillKnown;

const skillsFor = (observations: readonly MatrixProfession[], preferredKeys: ReadonlyMap<string, string> | undefined,
    keyOf: (key: string) => string, countFor: (key: string) => number) => {
    const professions = new Map<string, CoverageProfession>();
    for (const profession of observations) {
        const reportedKey = profession.professionKey;
        const key = keyOf(reportedKey);
        const current = professions.get(key);
        const preferred = preferredKeys?.get(key);
        if (current && (preferred ? preferred !== reportedKey : !isBetterSkill(profession, current))) continue;
        const { isSkillKnown, skill, recordedAt, source } = profession;
        professions.set(key, { key, reportedKey, isSkillKnown, skill, recordedAt, source, listedRecipes: countFor(key) });
    }
    return [...professions.values()];
};

/** Adapts the existing queries without treating fixture/manual recipes as addon observations. */
export const readCoverage = (matrix: ProfessionMatrix, secondary: SecondarySkills, recipes: readonly KnownRecipeObservation[],
    roster: { play: readonly CharacterPlayedTimeRow[]; altIds: ReadonlySet<string> }) => {
    const kinds = new Map(secondary.columns.map(column => [column.key, column]));
    const aliases = new Map(secondary.characters.flatMap(character => character.skills.map(skill => [skill.reportedKey, skill.skillKey] as const)));
    const keyOf = (key: string) => aliases.get(key) ?? withoutLegacyPrefix(key);
    const columns: CoverageColumn[] = [...new Set([...matrix.professionKeys.map(keyOf), ...kinds.keys()])]
        .filter(key => kinds.get(key)?.category !== 'class')
        .map(key => ({ key, name: kinds.get(key)?.name ?? withoutLegacyPrefix(key), isSecondary: kinds.get(key)?.category === 'secondary' }));
    const counts = listedRecipeCounts(recipes, keyOf);
    const preferredByCharacter = new Map(secondary.characters.map(character => [character.characterId.toString(),
        new Map(character.skills.map(skill => [skill.skillKey, skill.reportedKey]))]));
    const lastPlayed = new Map(roster.play.map(row => [row.id.toString(), row.lastSnapshotAt]));
    const characters: CoverageCharacter[] = matrix.characters.map(character => {
        const id = character.characterId.toString();
        const countFor = (key: string) => counts.get(recipeGroup(id, key))?.size ?? 0;
        const professions = skillsFor(character.professions, preferredByCharacter.get(id), keyOf, countFor);
        return { id, name: character.characterName, isAlt: roster.altIds.has(id), lastPlayedAt: lastPlayed.get(id), professions };
    });
    return { columns, characters };
};
