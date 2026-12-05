// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AttemptBasis } from '../AttemptBasis';

/** A per-attempt chance as a percentage, without rounding small chances to zero. */
export const formatChance = (chance: number): string =>
    `${(chance * 100).toLocaleString(undefined, { maximumSignificantDigits: 3 })}%`;

/** Reads a percentage the player typed. Empty means unknown; undefined means it is not a usable estimate. */
export const parseEstimate = (text: string): number | null | undefined => {
    const trimmed = text.trim().replace(/%$/, '').trim();
    if (!trimmed) return null;
    const percent = Number(trimmed.replace(',', '.'));
    return Number.isFinite(percent) && percent > 0 && percent <= 100 ? percent / 100 : undefined;
};

interface BasisFields {
    basis: AttemptBasis;
    instanceName?: string;
    routeId?: string;
    routeName?: string;
    area?: string;
}

export const basisLabel = (target: BasisFields): string => {
    switch (target.basis) {
        case AttemptBasis.instanceEntry:
            return `One attempt per entry into ${target.instanceName ?? 'the chosen instance'}`;
        case AttemptBasis.farmSession:
            return target.routeId
                ? `One attempt per ended farm session on ${target.routeName ?? target.routeId}`
                : `One attempt per ended farm session in ${target.area ?? 'the chosen area'}`;
        default:
            return 'Attempts added by hand';
    }
};

const timelineKinds: Record<string, string> = {
    Defined: 'Started hunting',
    InstanceEntry: 'Instance entry',
    FarmSession: 'Farm session ended',
    Manual: 'Added by hand',
    ObtainedManual: 'Marked obtained',
    ObtainedLootLog: 'Seen in your loot log',
};

export const timelineLabel = (kind: string, count: number): string => {
    if (kind === 'Manual') return count < 0 ? `Correction of ${Math.abs(count).toLocaleString()} by hand` : `${count.toLocaleString()} added by hand`;
    return timelineKinds[kind] ?? kind;
};
