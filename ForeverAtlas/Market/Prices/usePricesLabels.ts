// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMarketFormat } from '../useMarketFormat';
import { pricesText } from './pricesText';

/** Price screens' catalog with locale-aware money, quantity and instant formatting. Unknown categories read as Other. */
export const usePricesLabels = () => {
    const text = useTranslation(pricesText);
    const market = useMarketFormat();
    const categories: Record<string, string> = text.category;
    return {
        ...market,
        text,
        categoryLabel: (category: string) => Object.prototype.hasOwnProperty.call(categories, category) ? categories[category] : text.category.other,
        /** A volatility or spread percentage without a sign. */
        plainPercent: (value: number) => `${market.format.number(value, 1)}%`,
    };
};
