// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { AttemptBasis } from '../AttemptBasis';
import { fillTemplate } from '../../../Localization/fillTemplate';
import type { FarmingText } from '../../farmingText';

type DropText = FarmingText['drop'];

/** A per-attempt chance as a percentage, without rounding small chances to zero. */
export const formatChance = (chance: number, locale?: string): string =>
    `${(chance * 100).toLocaleString(locale, { maximumSignificantDigits: 3 })}%`;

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

export const basisLabel = (text: DropText['basis'], target: BasisFields): string => {
    switch (target.basis) {
        case AttemptBasis.instanceEntry:
            return fillTemplate(text.instanceEntry, { instance: target.instanceName ?? text.instanceFallback });
        case AttemptBasis.farmSession:
            return target.routeId
                ? fillTemplate(text.sessionRoute, { route: target.routeName ?? target.routeId })
                : fillTemplate(text.sessionArea, { area: target.area ?? text.areaFallback });
        default:
            return text.manual;
    }
};

export const timelineLabel = (text: DropText['timelineKinds'], kind: string, count: number, locale?: string): string => {
    const kinds: Record<string, string> = {
        Defined: text.defined,
        InstanceEntry: text.instanceEntry,
        FarmSession: text.farmSession,
        Manual: text.manual,
        ObtainedManual: text.obtainedManual,
        ObtainedLootLog: text.obtainedLootLog,
    };
    if (kind === 'Manual') return count < 0 ? fillTemplate(text.correction, { count: Math.abs(count).toLocaleString(locale) }) : fillTemplate(text.added, { count: count.toLocaleString(locale) });
    return kinds[kind] ?? kind;
};
