// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import type { CharacterComparison, ComparisonSkill, ComparisonTalent } from './Observing';
import { RoleEvidenceState } from './RoleEvidenceState';

const known = (value?: string | null) => value?.trim().toLowerCase() !== 'unknown' && !!value?.trim();
const same = (first: string, second: string) => first.trim().toLowerCase() === second.trim().toLowerCase();
const conflicts = (first: string, second: string) => known(first) && known(second) && !same(first, second);
const observed = (snapshot?: { completeness: SectionCompleteness } | null) =>
    snapshot?.completeness !== undefined && snapshot.completeness !== SectionCompleteness.unknown;

const compareRank = (target: number, actual?: number) => actual == null ? RoleEvidenceState.Unknown
    : actual < target ? RoleEvidenceState.Different : RoleEvidenceState.Matches;

const talentKey = ({ tab, index, name }: ComparisonTalent) => JSON.stringify([tab, index, name]);
const professionKey = ({ key, header }: ComparisonSkill) => JSON.stringify([key, header ?? '']);

export const buildRolePreview = (candidate: CharacterComparison, reference: CharacterComparison) => {
    const contextMismatch = candidate.isDemo !== reference.isDemo || conflicts(candidate.region, reference.region) || conflicts(candidate.ruleset, reference.ruleset);
    const contextUnknown = ![candidate.region, candidate.ruleset, reference.region, reference.ruleset].every(known);
    if (contextMismatch) return { contextMismatch, contextUnknown, gear: [], talents: [], professions: [], sameClass: false };

    const sameClass = !!candidate.class && !!reference.class && known(candidate.class) && same(candidate.class, reference.class);
    const gear = observed(reference.equipment) ? (reference.equipment?.slots ?? []).map(target => {
        const actual = observed(candidate.equipment) ? candidate.equipment?.slots.find(slot => slot.slot === target.slot) : undefined;
        const empty = observed(candidate.equipment) && (candidate.equipment?.emptySlots?.includes(target.slot) ?? false);
        const state = actual ? (actual.itemId === target.itemId ? RoleEvidenceState.Matches : RoleEvidenceState.Different)
            : empty ? RoleEvidenceState.Different : RoleEvidenceState.Unknown;
        return { target, actual, empty, state };
    }) : [];
    const talents = sameClass && observed(reference.talents) ? (reference.talents?.lines ?? []).filter(line => line.rank > 0).map(target => {
        const actual = observed(candidate.talents) ? candidate.talents?.lines.find(line => talentKey(line) === talentKey(target)) : undefined;
        return { target, actual, state: compareRank(target.rank, actual?.rank) };
    }) : [];
    const professions = observed(reference.professions) ? (reference.professions?.lines ?? []).map(target => {
        const actual = observed(candidate.professions) ? candidate.professions?.lines.find(line => professionKey(line) === professionKey(target)) : undefined;
        const state = !actual && candidate.professions?.completeness === SectionCompleteness.complete
            ? RoleEvidenceState.NotListed : compareRank(target.rank, actual?.rank);
        return { target, actual, state };
    }) : [];
    return { contextMismatch, contextUnknown, gear, talents, professions, sameClass };
};
