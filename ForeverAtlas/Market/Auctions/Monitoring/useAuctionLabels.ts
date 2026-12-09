// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMarketFormat } from '../../useMarketFormat';
import { auctionsText } from './auctionsText';

/** Own-auction catalog with locale-aware money and instants. */
export const useAuctionLabels = () => {
    const text = useTranslation(auctionsText);
    const market = useMarketFormat();
    return {
        ...market,
        text,
        /** Age of an observation, noting timestamps in the future. */
        observationAge: (time: Date) => time.getTime() > Date.now()
            ? market.format.fill(text.row.futureTimestamp, { time: market.dateTime(time) })
            : market.format.fill(text.row.age, { relative: market.relative(time), time: market.dateTime(time) }),
    };
};
