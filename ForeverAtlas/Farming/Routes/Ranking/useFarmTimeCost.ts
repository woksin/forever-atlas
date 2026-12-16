// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { RankingForWorkspace } from './Ranking';
import { farmTimeCostText } from './farmTimeCostText';
import { formatFarmTimeCost } from './formatFarmTimeCost';

/** A shared formatter bound to this workspace's live farm ranking. */
export const useFarmTimeCost = (workspaceId: Guid, enabled: boolean) => {
    const [result] = RankingForWorkspace.when(enabled).use({ workspaceId });
    const text = useTranslation(farmTimeCostText);
    const locale = useLocale()?.formatLocale;

    if (!enabled || !result.isReady) return () => undefined;

    const hasRanking = result.isSuccess && result.isAuthorized;
    return (copper = 0): string | undefined => {
        if (!(copper > 0) || !Number.isFinite(copper)) return;
        return hasRanking ? formatFarmTimeCost(copper, result.data, text, locale) : text.unavailable;
    };
};
