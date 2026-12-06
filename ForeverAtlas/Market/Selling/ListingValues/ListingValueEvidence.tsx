// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel, type HistoryDepth } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { TableCell, TableSortLabel, Typography } from '@mui/material';
import { formatSignedCopper } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { listingValueText } from './listingValueText';

type Value = { expectedCopper?: number | null; sampleSize: number; source: string; hasDeposit: boolean; proposedUnitCopper: number; historyDepth?: HistoryDepth | null };

export const ListingValueEvidence = ({ value, showPrice }: { value?: Value | null; showPrice?: boolean }) => {
    const text = useTranslation(listingValueText);
    const format = useMessageFormat();
    if (!value) return <span>—</span>;

    const sources: Record<string, string> = { item: text.item, below: text.below, near: text.near, above: text.above };
    const amount = value.expectedCopper;
    return <>
        {amount == null ? text.insufficient : format.fill(text.estimated, {
            amount: formatSignedCopper(Math.sign(amount) * Math.round(Math.abs(amount)), format.locale),
        })}
        <Typography variant='caption' component='span' display='block' color='text.secondary'>
            {format.fill(text.evidence, { source: sources[value.source] ?? value.source, count: value.sampleSize })}
            {amount != null && ` · ${text.feeAssumption}`}
            {amount != null && !value.hasDeposit ? ` · ${text.depositUnknown}` : ''}
        </Typography>
        <PriceHistoryLabel depth={value.historyDepth} />
        {showPrice && <Typography variant='caption' component='span' display='block' color='text.secondary'>
            {format.fill(text.unitPrice, { amount: formatSignedCopper(value.proposedUnitCopper, format.locale) })}
        </Typography>}
    </>;
};

export const ListingValueHeading = ({ sorted, onToggle }: { sorted: boolean; onToggle: () => void }) => {
    const text = useTranslation(listingValueText);
    return <TableCell scope='col' sortDirection={sorted ? 'desc' : false}>
        <TableSortLabel active={sorted} direction='desc' onClick={onToggle} aria-label={sorted ? text.resetSort : text.sort}>
            {text.title}
        </TableSortLabel>
    </TableCell>;
};

/** Explicit opt-in only; missing estimates go last and ties retain the original order. */
export const byListingValue = <T extends { sellThroughValue?: Value | null }>(rows: T[], sorted: boolean): T[] => {
    const valueOf = (row: T) => row.sellThroughValue?.expectedCopper ?? -Infinity;
    return sorted ? [...rows].sort((a, b) => valueOf(b) - valueOf(a) || 0) : rows;
};
