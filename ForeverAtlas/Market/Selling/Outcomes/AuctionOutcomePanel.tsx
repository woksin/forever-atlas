// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { useSellLabels } from '../useSellLabels';
import { AuctionOutcomesInWorkspace, type AuctionOutcomeHistory, type ObservedItemOutcomes } from './Outcomes';

const VisibleRows = 50;

const OutcomeRow = ({ row, minimum }: { row: ObservedItemOutcomes; minimum: number }) => {
    const { text: { outcomes: text }, format, probability, outcomeSource } = useSellLabels();
    const item = row.itemId != null
        ? format.fill(text.withId, { item: row.itemName ?? text.item, id: row.itemId })
        : row.itemName;

    return <TableRow>
        <TableCell component='th' scope='row'>
            {item}
            {row.itemId == null && <Typography variant='caption' display='block' color='text.secondary'>{text.nameOnly}</Typography>}
        </TableCell>
        <TableCell>{format.fill(text.counts, { sold: row.sold, expired: row.expired, cancelled: row.cancelled, sample: row.sampleSize })}</TableCell>
        <TableCell>{outcomeSource(row)}</TableCell>
        <TableCell align='right'>{probability(row.sellThrough)}</TableCell>
        <TableCell align='right'>{row.expiryEstimate != null ? probability(row.expiryEstimate)
            : row.sampleSize < minimum ? text.insufficient : text.unconfirmedItem}</TableCell>
    </TableRow>;
};

const OutcomeTable = ({ rows, minimum, titleId }: { rows: ObservedItemOutcomes[]; minimum: number; titleId: string }) => {
    const { text: { outcomes: text }, format } = useSellLabels();
    const visible = rows.slice(0, VisibleRows);
    return <>
        <TableContainer component={Paper} variant='outlined' tabIndex={0} role='region' aria-labelledby={titleId}>
            <Table size='small' aria-labelledby={titleId} sx={scrollTableSx}>
                <TableHead><TableRow>
                    <TableCell scope='col'>{text.item}</TableCell>
                    <TableCell scope='col'>{text.observations}</TableCell>
                    <TableCell scope='col'>{text.sources}</TableCell>
                    <TableCell scope='col' align='right'>{text.sellThrough}</TableCell>
                    <TableCell scope='col' align='right'>{text.expiry}</TableCell>
                </TableRow></TableHead>
                <TableBody>{visible.map(row => <OutcomeRow key={row.key} row={row} minimum={minimum} />)}</TableBody>
            </Table>
        </TableContainer>
        {rows.length > visible.length && <Typography variant='caption' color='text.secondary'>
            {format.fill(text.limited, { shown: visible.length, total: rows.length })}
        </Typography>}
    </>;
};

const matchesItem = (term: string) => (row: ObservedItemOutcomes) =>
    !term || row.itemName?.toLowerCase().includes(term) || (row.itemId != null && String(row.itemId).includes(term));

export const AuctionOutcomePanel = ({ result, isDemo, term = '' }: {
    result: QueryResultWithState<AuctionOutcomeHistory>; isDemo: boolean; term?: string;
}) => {
    const { text: { outcomes: text }, format } = useSellLabels();
    const titleId = useId();
    const data = result.data;
    const rows = (data?.rows ?? []).filter(matchesItem(term));

    return <Box component='section' aria-labelledby={titleId} sx={{ display: 'grid', gap: 1, minWidth: 0 }}>
        <Typography id={titleId} variant='h6' component='h2'>{text.title}</Typography>
        {isDemo ? <Typography role='status' color='text.secondary'>{text.demo}</Typography> : <>
            <Typography variant='body2' color='text.secondary'>{text.source}</Typography>
            <QueryState {...result}>
                {data?.windowDays != null && <Typography variant='body2' color='text.secondary'>
                    {format.fill(text.window, { days: data.windowDays, minimum: data.minimumOutcomes })}
                </Typography>}
                <Typography variant='body2' color='text.secondary'>{text.priceGap}</Typography>
                {rows.length === 0 ? <Typography role='status' color='text.secondary'>{text.empty}</Typography>
                    : <OutcomeTable rows={rows} minimum={data.minimumOutcomes} titleId={titleId} />}
            </QueryState>
        </>}
    </Box>;
};

export const ItemAuctionOutcomes = ({ workspaceId, itemId, isDemo }: { workspaceId: Guid; itemId: number; isDemo: boolean }) => {
    const [result] = AuctionOutcomesInWorkspace.when(!isDemo).use({ workspaceId, itemId });
    return <AuctionOutcomePanel result={result} isDemo={isDemo} />;
};
