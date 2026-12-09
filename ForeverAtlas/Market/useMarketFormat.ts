// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { formatRelative } from '../Design/format';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { formatDateTime, formatPercent, formatPrice, formatQuantity } from './marketFormat';
import { marketText } from './marketText';

/** Market price, quantity, percent and instant formatting in the active locale, plus the shared market catalog. Missing values stay a dash. */
export const useMarketFormat = () => {
    const text = useTranslation(marketText);
    const format = useMessageFormat();
    const locale = format.locale;
    return {
        text,
        format,
        price: (copper: number | undefined | null) => formatPrice(copper, locale),
        quantity: (quantity: number | undefined | null) => formatQuantity(quantity, locale),
        percent: (percent: number | undefined | null) => formatPercent(percent, locale),
        dateTime: (value: Date | string | undefined) => formatDateTime(value, locale, text.common.never),
        relative: (value: Date | string | undefined) => formatRelative(value, new Date(), locale),
    };
};
