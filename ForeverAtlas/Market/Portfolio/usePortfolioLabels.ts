// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Freshness } from '../Freshness';
import { useMarketFormat } from '../useMarketFormat';
import { portfolioText } from './portfolioText';

/** Portfolio catalog with locale-aware money and quantity formatting. */
export const usePortfolioLabels = () => {
    const text = useTranslation(portfolioText);
    const market = useMarketFormat();
    const freshnessLabels: Record<Freshness, string> = {
        [Freshness.Fresh]: market.text.freshness.fresh,
        [Freshness.Aging]: market.text.freshness.aging,
        [Freshness.Stale]: market.text.freshness.stale,
        [Freshness.Unknown]: market.text.freshness.unknown,
    };
    return { ...market, text, freshnessLabels };
};
