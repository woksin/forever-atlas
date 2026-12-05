// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { formatCopper } from '../../Design/format';
import { useMarketFormat } from '../useMarketFormat';
import { sellText } from './sellText';

const lookup = (labels: Record<string, string>, key: string | null | undefined): string =>
    key != null && Object.prototype.hasOwnProperty.call(labels, key) ? labels[key] : key ?? '';

/** Sell catalog with locale-aware money and instants. Unknown tokens (locations, confidence) are shown as given. */
export const useSellLabels = () => {
    const text = useTranslation(sellText);
    const market = useMarketFormat();
    const locale = market.format.locale;
    return {
        ...market,
        text,
        /** Copper as `12g 34s 56c` in the locale, or Unknown. */
        copper: (value?: number | null) => value == null ? text.common.unknown : formatCopper(value, locale),
        /** An unsigned proportion (0 to 1), formatted as a percentage in the active locale. */
        probability: (fraction: number) => new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 1 }).format(fraction),
        /** Stored copper sums as big integers for the proceeds line. */
        bigCopper: (value: bigint) => `${(value / 10000n).toLocaleString(locale)}g ${value % 10000n / 100n}s ${value % 100n}c`,
        /** Empty when the instant is missing. */
        instant: (value?: Date | string | null) => value == null ? '' : market.dateTime(value),
        outcomeSource: ({ usesJournalator, usesAtlasMail }: { usesJournalator: boolean; usesAtlasMail: boolean }) =>
            usesJournalator && usesAtlasMail ? text.outcomes.bothSources : usesJournalator ? text.outcomes.journalator : text.outcomes.atlasMail,
        locationLabel: (location: string) => lookup(text.location as Record<string, string>, location),
        confidenceLabel: (level: string) => lookup({ low: text.settings.thresholds.low, medium: text.settings.thresholds.medium, high: text.settings.thresholds.high }, level),
    };
};
