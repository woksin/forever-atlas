// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterDirectoryEntry } from '../../Characters/Roster/Directory/Directory';
import { CharacterRole } from '../../Characters/Roster/Roles/CharacterRole';
import { isStale } from '../../Design/format';
import { LoginPriority } from './LoginPriority';
import type { LoginReason } from './LoginReason';

const compareOptional = (left: number | undefined, right: number | undefined) =>
    (left ?? Number.MAX_SAFE_INTEGER) - (right ?? Number.MAX_SAFE_INTEGER);

const compareReasons = (left: LoginReason, right: LoginReason) =>
    left.priority - right.priority || Number(!!left.stale) - Number(!!right.stale) ||
    compareOptional(left.deadline?.getTime(), right.deadline?.getTime()) || compareOptional(left.adviceRank, right.adviceRank);

const timeRange = (reason: LoginReason, verifyOnly: boolean) => {
    // Allow 1–2 minutes to switch characters. For a chore/check add 1–3 minutes; no travel or group run is assumed.
    if (verifyOnly || !reason.adviceMinutes) return { low: 2, high: 5 };
    // For a Today pick, use the advisor's duration and allow 50% extra at the high end.
    return { low: 1 + reason.adviceMinutes, high: 2 + Math.ceil(1.5 * reason.adviceMinutes) };
};

interface PlanningContext {
    now: Date;
    availableMinutes?: number;
    refreshLabel: string;
}

const reasonsByCharacter = (reasons: readonly LoginReason[]) => {
    const byCharacter = new Map<string, LoginReason[]>();
    for (const reason of reasons) {
        const group = byCharacter.get(reason.characterId);
        if (group) group.push(reason);
        else byCharacter.set(reason.characterId, [reason]);
    }
    return byCharacter;
};

const stopFor = (character: CharacterDirectoryEntry, reasons: LoginReason[], { now, refreshLabel }: PlanningContext) => {
    const id = character.id.toString();
    const oldCharacter = isStale(character.lastObservedAt, now);
    const rows = [...reasons].sort((left, right) => compareReasons(left, right) || left.key.localeCompare(right.key));
    if (oldCharacter) rows.unshift({
        key: 'character', characterId: id, label: refreshLabel, to: `/characters/${id}`,
        priority: LoginPriority.Verify, stale: true, evidenceAt: new Date(character.lastObservedAt),
    });
    const first = rows[0];
    if (!first) return [];
    const verifyOnly = oldCharacter || first.priority === LoginPriority.Verify;
    const stale = oldCharacter || (verifyOnly && rows.some(row => row.stale));
    const isMain = !!character.roles?.includes(CharacterRole.main);
    return [{ character, rows, first, verifyOnly, stale, isMain, ...timeRange(first, verifyOnly) }];
};

type Stop = ReturnType<typeof stopFor>[number];

const fitToBudget = (stops: Stop[], availableMinutes?: number) => {
    let remaining = availableMinutes;
    return stops.map(stop => {
        if (stop.verifyOnly || remaining === undefined) return { ...stop, fits: undefined };
        const fits = stop.high <= remaining;
        if (fits) remaining -= stop.high;
        return { ...stop, fits };
    }).sort((left, right) => Number(right.fits === true) - Number(left.fits === true));
};

export const planLoginRoute = (roster: readonly CharacterDirectoryEntry[], reasons: readonly LoginReason[], context: PlanningContext) => {
    const byCharacter = reasonsByCharacter(reasons);
    const stops = roster.flatMap(character => stopFor(character, byCharacter.get(character.id.toString()) ?? [], context)).sort((left, right) =>
        Number(left.stale) - Number(right.stale) || Number(left.verifyOnly) - Number(right.verifyOnly) ||
        compareReasons(left.first, right.first) || Number(right.isMain) - Number(left.isMain) ||
        left.character.id.toString().localeCompare(right.character.id.toString()));
    return fitToBudget(stops, context.availableMinutes);
};
