// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Button, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { formatCopper } from '../../../Design/format';
import { SellAdvice } from './Advisor';
import { SellDecision } from './SellDecision';

const decisions = {
    [SellDecision.keep]: 'Keep', [SellDecision.post]: 'Post', [SellDecision.vendor]: 'Vendor', [SellDecision.unknown]: 'Unknown',
};
const copper = (value?: number | null) => value == null ? 'Unknown' : formatCopper(value);
const timestamp = (value?: Date | string | null) => value == null ? '' : new Date(value).toISOString();
const columns = ['Character', 'Item', 'Item ID', 'Quantity', 'Location', 'Stack number', 'Stock observed', 'Stock knowledge', 'Stock source', 'Market',
    'Advice', 'Reason', 'Fixture', 'Ask copper per item', 'Reference copper per item', 'Reference method', 'Auction provider', 'Auction fact type',
    'Auction observed', 'Confidence', 'Listings', 'Units listed', 'Post target copper per item', 'Cut basis points', 'Deposit loss copper',
    'Fee source', 'Fee recorded', 'After cut copper', 'Vendor copper per item', 'Vendor source', 'Vendor recorded',
    'Estimated proceeds copper', 'Evidence expires'];

// Quoting alone does not prevent spreadsheet formula interpretation of names or source strings.
const cell = (value: unknown): string => {
    if (value == null) return '""';
    const raw = String(value);
    const safe = typeof value === 'string' && /^[\s\uFEFF]*[=+\-@\t\r\n]/.test(raw) ? `'${raw}` : raw;
    return `"${safe.replace(/"/g, '""')}"`;
};

const csvRow = (row: SellAdvice) => [row.characterName, row.itemName, row.itemId, row.quantity, row.location, row.stackNumber,
    timestamp(row.stockObservedAt), row.stockKnowledge, row.stockSource, row.market, decisions[row.decision], row.reasons.join('; '), row.auction?.isFixture,
    row.auction?.askCopper, row.auction?.referenceCopper, row.auction?.referenceMethod, row.auction?.provider, row.auction?.factType,
    timestamp(row.auction?.observedAt), row.auction?.confidence, row.auction?.listings, row.auction?.availableQuantity, row.auctionUnitCopper,
    row.fees?.cutBasisPoints, row.fees?.depositCopper, row.fees?.source, timestamp(row.fees?.recordedAt), row.afterCutCopper,
    row.vendor?.unitCopper, row.vendor?.source, timestamp(row.vendor?.recordedAt), row.proceedsCopper, timestamp(row.evidenceExpiresAt)];

const downloadCsv = (rows: SellAdvice[]) => {
    const content = [columns, ...rows.map(csvRow)].map(line => line.map(cell).join(',')).join('\r\n');
    const url = URL.createObjectURL(new Blob([content], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'sell-or-keep.csv';
    document.body.append(link);
    try { link.click(); }
    finally { link.remove(); setTimeout(() => URL.revokeObjectURL(url), 1000); }
};

const Proceeds = ({ rows }: { rows: SellAdvice[] }) => {
    const totals = { real: 0n, fixture: 0n, unknown: 0 };
    for (const row of rows) {
        if (row.decision === SellDecision.keep) continue;
        if (row.proceedsCopper == null) totals.unknown++;
        else if (row.auction?.isFixture) totals.fixture += BigInt(row.proceedsCopper);
        else totals.real += BigInt(row.proceedsCopper);
    }
    const gold = (value: bigint) => `${(value / 10000n).toLocaleString()}g ${value % 10000n / 100n}s ${value % 100n}c`;
    return <Typography variant='body2'>Filtered estimates: {gold(totals.real)} from non-fixture evidence · {totals.unknown} stacks without known proceeds.
        {totals.fixture > 0n && ` Synthetic fixture estimates (separate): ${gold(totals.fixture)}.`}</Typography>;
};

const PriceEvidence = ({ row }: { row: SellAdvice }) => <>
    {row.auction ? <>
        {row.auction.isFixture && <Chip variant='outlined' color='warning' size='small' label='Synthetic fixture' />}
        <Typography variant='body2'>Ask {copper(row.auction.askCopper)} · Reference {copper(row.auction.referenceCopper)} ({row.auction.referenceMethod})</Typography>
        <Typography variant='caption' display='block'>{row.market} · {row.auction.provider} ({row.auction.factType}) · {row.auction.confidence} confidence · {timestamp(row.auction.observedAt)}</Typography>
    </> : <Typography variant='body2'>Auction prices unknown{row.market ? ` · ${row.market}` : ''}</Typography>}
    <Typography variant='body2'>{row.fees ? `Cut ${row.fees.cutBasisPoints / 100}% · Deposit loss ${copper(row.fees.depositCopper)} · ${row.fees.source} (${timestamp(row.fees.recordedAt)})` : 'Auction fees unknown'}</Typography>
    <Typography variant='body2'>Vendor {row.vendor ? `${copper(row.vendor.unitCopper)} each · player observed: ${row.vendor.source} (${timestamp(row.vendor.recordedAt)})` : 'price unknown'}</Typography>
</>;

export const SellResults = ({ rows }: { rows: SellAdvice[] }) => <Box sx={{ display: 'grid', gap: 1 }}>
    <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, flexWrap: 'wrap' }}>
        <Proceeds rows={rows} /><Button onClick={() => downloadCsv(rows)}>Export filtered CSV</Button>
    </Box>
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Sell or keep advice'>
            <TableHead><TableRow>{['Stack', 'Advice', 'Prices and provenance', 'Estimated proceeds'].map(header => <TableCell key={header}>{header}</TableCell>)}</TableRow></TableHead>
            <TableBody>{rows.map(row => <TableRow key={`${row.characterId}:${row.location}:${row.stackNumber}`}>
                <TableCell>{row.itemName} ×{row.quantity} · #{row.itemId}<Typography variant='caption' display='block'>
                    {row.characterName} · {row.location} · {row.stockKnowledge} · {timestamp(row.stockObservedAt)}{row.stockSource && ` · ${row.stockSource}`}
                </Typography></TableCell>
                <TableCell><strong>{decisions[row.decision]}</strong><Typography variant='body2'>{row.reasons.join(' ')}</Typography></TableCell>
                <TableCell><PriceEvidence row={row} /></TableCell>
                <TableCell>{row.decision === SellDecision.keep ? 'Not for sale' : copper(row.proceedsCopper)}
                    {row.auctionUnitCopper != null && <Typography variant='caption' display='block'>Ask target: {copper(row.auctionUnitCopper)} each</Typography>}
                    {row.afterCutCopper != null && <Typography variant='caption' display='block'>After cut: {copper(row.afterCutCopper)} before deposit loss</Typography>}
                    {row.evidenceExpiresAt != null && <Typography variant='caption' display='block'>Evidence expires {timestamp(row.evidenceExpiresAt)}</Typography>}
                </TableCell>
            </TableRow>)}</TableBody>
        </Table>
    </TableContainer>
</Box>;
