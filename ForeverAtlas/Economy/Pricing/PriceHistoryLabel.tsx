// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { defineTranslations } from '@cratis/arc/localization';
import { Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';

export const priceDepthText = defineTranslations('en', {
    scans: '{count} scans', scan: '{count} scan', days: '{count} days', day: '{count} day',
    depth: '{scans} over {days}', warming: 'Warming up',
    warmingItems: 'Warming up: {count} items have too little scan history for typical-price comparisons.',
    rule: 'Price history needs at least 3 priced scans on 3 different days (UTC).',
}, {
    nb: {
        scans: '{count} skanninger', scan: '{count} skanning', days: '{count} dager', day: '{count} dag',
        depth: '{scans} over {days}', warming: 'Varmer opp',
        warmingItems: 'Varmer opp: {count} varer har for lite skannehistorikk til å sammenligne med typisk pris.',
        rule: 'Prishistorikken trenger minst 3 skanninger med pris på 3 forskjellige dager (UTC).',
    },
});

export interface HistoryDepth { scans: number; days: number; isWarmingUp: boolean }

export const usePriceHistoryText = () => {
    const text = useTranslation(priceDepthText);
    const format = useMessageFormat();
    return {
        rule: text.rule,
        label: (depth: HistoryDepth) => {
            const scans = format.fill(depth.scans === 1 ? text.scan : text.scans, { count: depth.scans });
            const days = format.fill(depth.days === 1 ? text.day : text.days, { count: depth.days });
            const label = format.fill(text.depth, { scans, days });
            return depth.isWarmingUp ? `${text.warming} · ${label}` : label;
        },
    };
};

export const PriceHistoryLabel = ({ depth }: { depth?: HistoryDepth | null }) => {
    const { rule, label } = usePriceHistoryText();
    return depth && <Typography component='span' variant='caption' display='block' color='text.secondary' title={rule}>
        {label(depth)}
    </Typography>;
};
