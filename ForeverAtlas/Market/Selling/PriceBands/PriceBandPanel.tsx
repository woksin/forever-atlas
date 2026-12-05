// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useId } from 'react';
import { Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { useSellLabels } from '../useSellLabels';
import { PriceBandsForItem, type ItemPriceBandHistory } from './PriceBands';

const BandTable = ({ data, titleId }: { data: ItemPriceBandHistory; titleId: string }) => {
    const { text: { priceBands: text, outcomes }, format, probability } = useSellLabels();
    const bounds = { lower: data.lowerPercent, upper: data.upperPercent };
    const labels: Record<string, string> = {
        below: format.fill(text.below, bounds), near: format.fill(text.near, bounds), above: format.fill(text.above, bounds),
    };

    return <TableContainer component={Paper} variant='outlined' tabIndex={0} role='region' aria-labelledby={titleId}>
        <Table size='small' aria-labelledby={titleId} sx={scrollTableSx}>
            <TableHead><TableRow>
                <TableCell scope='col'>{text.band}</TableCell>
                <TableCell scope='col'>{text.observations}</TableCell>
                <TableCell scope='col' align='right'>{text.sellThrough}</TableCell>
            </TableRow></TableHead>
            <TableBody>{data.bands.filter(row => row.historyDepth).map(row => <TableRow key={row.band}>
                <TableCell component='th' scope='row'>{labels[row.band] ?? row.band}<PriceHistoryLabel depth={row.historyDepth} /></TableCell>
                <TableCell>{format.fill(outcomes.counts, { sold: row.sold, expired: row.expired, cancelled: row.cancelled, sample: row.sampleSize })}</TableCell>
                <TableCell align='right'>{row.sellThrough != null ? probability(row.sellThrough)
                    : format.fill(text.insufficient, { minimum: data.minimumOutcomes })}</TableCell>
            </TableRow>)}</TableBody>
        </Table>
    </TableContainer>;
};

/** Sell-through of one item by listing price against the market value then. Unmatched outcomes are counted, never placed. */
export const ItemPriceBands = ({ workspaceId, itemId, isDemo }: { workspaceId: Guid; itemId: number; isDemo: boolean }) => {
    const { text: { priceBands: text }, format } = useSellLabels();
    const [result] = PriceBandsForItem.when(!isDemo).use({ workspaceId, itemId });
    const titleId = useId();
    const data = result.data;

    return <Box component='section' aria-labelledby={titleId} sx={{ display: 'grid', gap: 1, minWidth: 0 }}>
        <Typography id={titleId} variant='h6' component='h2'>{text.title}</Typography>
        {isDemo ? <Typography role='status' color='text.secondary'>{text.demo}</Typography> : <QueryState {...result}>
            {!data?.outcomes ? <Typography role='status' color='text.secondary'>{text.empty}</Typography> : <>
                <Typography variant='body2' color='text.secondary'>
                    {format.fill(text.rule, { days: data.windowDays, hours: data.matchWindowHours })}
                </Typography>
                <Typography variant='body2' color='text.secondary'>
                    {format.fill(text.reference, { hours: data.marketValueMaxAgeHours })} {text.partial}
                </Typography>
                {data.bands.some(row => row.historyDepth) && <BandTable data={data} titleId={titleId} />}
                <PriceHistoryLabel depth={data.warmingUpDepth} />
                <Typography variant='body2' color='text.secondary'>
                    {format.fill(text.excluded, { unknown: data.priceUnknown, total: data.outcomes, noMarket: data.noMarketValue })}
                </Typography>
            </>}
        </QueryState>}
    </Box>;
};
