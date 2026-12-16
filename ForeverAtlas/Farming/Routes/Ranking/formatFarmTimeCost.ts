// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { fillTemplate } from '../../../Localization/fillTemplate.ts';
import type { FarmRouteRanking } from './Ranking';
import type { farmTimeCostText } from './farmTimeCostText';

type CostRoute = Pick<FarmRouteRanking, 'rank' | 'name' | 'estimateCopperPerHour' | 'paceRange'>;
type CostText = Pick<ReturnType<typeof farmTimeCostText.forLocale>, 'range' | 'estimate' | 'noRate'>;

const hasRate = (rate: number): boolean => Number.isFinite(rate) && rate > 0;

const observedPace = ({ paceRange }: CostRoute) =>
    paceRange && hasRate(paceRange.calmCopperPerHour) && hasRate(paceRange.fastCopperPerHour)
        && paceRange.calmCopperPerHour <= paceRange.fastCopperPerHour ? paceRange : undefined;

// Allow a little more precision for tiny costs so a positive need never reads as zero hours.
const formatHours = (hours: number, locale?: string): string => new Intl.NumberFormat(locale,
    hours < 0.1 ? { maximumSignificantDigits: 1 } : { maximumFractionDigits: 1 }).format(hours);

/** Converts the existing copper amount using the highest-ranked route with a usable rate. */
export const formatFarmTimeCost = (copper: number, routes: readonly CostRoute[], text: CostText, locale?: string): string => {
    const best = routes.reduce<CostRoute | undefined>((best, route) =>
        (!best || route.rank < best.rank) && (hasRate(route.estimateCopperPerHour) || observedPace(route)) ? route : best, undefined);
    if (!best) return text.noRate;

    const route = best.name;
    const pace = observedPace(best);
    if (pace) return fillTemplate(text.range, {
        route,
        fastHours: formatHours(copper / pace.fastCopperPerHour, locale),
        calmHours: formatHours(copper / pace.calmCopperPerHour, locale),
    });
    return fillTemplate(text.estimate, { route, hours: formatHours(copper / best.estimateCopperPerHour, locale) });
};
