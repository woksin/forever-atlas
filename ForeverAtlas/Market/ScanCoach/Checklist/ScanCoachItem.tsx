// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Paper, Stack, Typography } from '@mui/material';
import { formatCopper, formatRelative } from '../../../Design/format';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { dealLabel } from '../../Deals/dealText';
import { dealWatchText } from '../../Deals/Watching/dealWatchText';
import type { ScanChecklistItem } from './Checklist';
import { scanCoachText } from './scanCoachText';

interface ScanCoachItemProps {
    item: ScanChecklistItem;
    names: ItemNames;
    fallbackName?: string;
    asOf: Date;
}

export const ScanCoachItem = ({ item, names, fallbackName, asOf }: ScanCoachItemProps) => {
    const text = useTranslation(scanCoachText);
    const { sources } = useTranslation(dealWatchText);
    const format = useMessageFormat();
    const age = (at: Date) => formatRelative(at, new Date(asOf), format.locale);
    const dayOnly = item.isScanDay;
    const lastScan = item.lastScanAt && item.scanProvider
        ? format.fill(dayOnly ? text.scanDay : text.scan, {
            age: age(item.lastScanAt), source: dealLabel(sources, item.scanProvider),
            time: dayOnly ? new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(item.lastScanAt))
                : format.instant(item.lastScanAt),
        }) : text.unknownScan;
    const reasons = [item.isWatched ? text.watched : null, item.isStocked ? text.stocked : null].filter(Boolean).join(' · ');

    return <Paper component='li' variant='outlined' sx={{ listStyle: 'none', p: 1.5 }}>
        <Stack spacing={0.5}>
            <Typography variant='subtitle2'><ItemLabel itemId={item.itemId} names={names} fallback={fallbackName} /> · {reasons}</Typography>
            <Typography variant='body2'>{lastScan}</Typography>
            <PriceHistoryLabel depth={item.historyDepth} />
            <Typography variant='body2'>{item.valueAtStakeCopper == null ? text.unknownValue
                : format.fill(text.value, { value: formatCopper(item.valueAtStakeCopper, format.locale) })}</Typography>
            {item.pricedQuantity != null && item.stockObservedAt != null && <Typography variant='body2' color='text.secondary'>
                {format.fill(text.pricedStock, { count: item.pricedQuantity, age: age(item.stockObservedAt) })}
            </Typography>}
        </Stack>
    </Paper>;
};
