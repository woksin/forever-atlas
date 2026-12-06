// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { postingRuleText } from '../PostingRules/postingRuleText';
import { PostingRuleAdvice } from '../PostingRules/PostingRuleAdvice';

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { Guid } from '@cratis/fundamentals';
import { useState, type ReactNode } from 'react';
import { Box, Button, Chip, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useSellLabels } from '../useSellLabels';
import { byListingValue, ListingValueEvidence, ListingValueHeading } from '../ListingValues/ListingValueEvidence';
import { SellAdvice } from './Advisor';
import { SellDecision } from './SellDecision';
import { CardTable } from '../../../Design/CardTable';
import { StockDetails, StockSummary } from '../../../Inventory/Stock/Claims/StockEvidence';

// The CSV is a data export and stays English.
const csvDecisions = {
    [SellDecision.keep]: 'Keep', [SellDecision.post]: 'Post', [SellDecision.vendor]: 'Vendor', [SellDecision.unknown]: 'Unknown',
};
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
    const safe = typeof value === 'string' && /^\s*[=+\-@＝＋－＠\t\r\n]/.test(raw) ? `'${raw}` : raw;
    return `"${safe.replace(/"/g, '""')}"`;
};

const csvRow = (row: SellAdvice) => [row.characterName, row.itemName, row.itemId, row.quantity, row.location, row.stackNumber,
    timestamp(row.stockObservedAt), row.stockKnowledge, row.stockSource, row.market, csvDecisions[row.decision], row.reasons.join('; '), row.auction?.isFixture,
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
    const { text, format, bigCopper } = useSellLabels();
    const totals = { real: 0n, fixture: 0n, unknown: 0 };
    for (const row of rows) {
        if (row.decision === SellDecision.keep) continue;
        if (row.proceedsCopper == null) totals.unknown++;
        else if (row.auction?.isFixture) totals.fixture += BigInt(row.proceedsCopper);
        else totals.real += BigInt(row.proceedsCopper);
    }
    return <Typography variant='body2'>{format.fill(text.results.proceeds, { amount: bigCopper(totals.real), unknown: totals.unknown })}
        {totals.fixture > 0n && format.fill(text.results.fixtureProceeds, { amount: bigCopper(totals.fixture) })}
        {rows.some(row => row.decision === SellDecision.post && row.proceedsCopper != null) && ` · ${text.results.feeAssumption}`}</Typography>;
};

const PriceEvidence = ({ row }: { row: SellAdvice }) => {
    const { text, format, copper, instant, confidenceLabel } = useSellLabels();
    return <>
        {row.auction ? <>
            {row.auction.isFixture && <Chip variant='outlined' color='warning' size='small' label={text.results.fixture} />}
            <Typography variant='body2'>{format.fill(text.results.askReference, { ask: copper(row.auction.askCopper), reference: copper(row.auction.referenceCopper), method: row.auction.referenceMethod })}</Typography>
            <PriceHistoryLabel depth={row.auction.historyDepth} />
            <Typography variant='caption' display='block'>{format.fill(text.results.provenance, {
                market: row.market ?? '', provider: row.auction.provider, factType: row.auction.factType,
                confidence: confidenceLabel(row.auction.confidence), time: instant(row.auction.observedAt),
            })}</Typography>
        </> : <Typography variant='body2'>{row.market ? format.fill(text.results.pricesUnknownMarket, { market: row.market }) : text.results.pricesUnknown}</Typography>}
        <Typography variant='body2'>{row.fees
            ? format.fill(text.results.fees, { percent: format.number(row.fees.cutBasisPoints / 100, 2), deposit: copper(row.fees.depositCopper), source: row.fees.source === 'workspace-assumptions' ? text.results.feeAssumption : row.fees.source, time: instant(row.fees.recordedAt) })
            : text.results.feesUnknown}</Typography>
        <Typography variant='body2'>{row.vendor
            ? format.fill(text.results.vendor, { price: copper(row.vendor.unitCopper), source: row.vendor.source, time: instant(row.vendor.recordedAt) })
            : text.results.vendorUnknown}</Typography>
    </>;
};

interface SellResultsProps {
    workspaceId: Guid;
    rows: SellAdvice[];
    observedEvidence: (itemId: number) => ReactNode;
}

export const SellResults = ({ workspaceId, rows, observedEvidence }: SellResultsProps) => {
    const { text, format, copper, instant, locationLabel } = useSellLabels();
    const posting = useTranslation(postingRuleText);
    const [sortByValue, setSortByValue] = useState(false);
    const decisions = {
        [SellDecision.keep]: text.decision.keep, [SellDecision.post]: text.decision.post, [SellDecision.vendor]: text.decision.vendor, [SellDecision.unknown]: text.decision.unknown,
    };
    const headings = [text.results.headings.stack, text.results.headings.advice, text.results.headings.prices, text.results.headings.proceeds];
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, flexWrap: 'wrap' }}>
            <ExportNotice audience={ExportAudience.Private} />
            <Proceeds rows={rows} /><Button onClick={() => downloadCsv(rows)}>{text.results.exportCsv}</Button>
        </Box>
        {rows.some(row => row.posting) && <Typography variant='body2'>{posting.baseline}</Typography>}
        <TableContainer component={Paper} variant='outlined'>
            <CardTable size='small' aria-label={text.results.tableLabel}>
                <TableHead><TableRow>
                    {headings.map(header => <TableCell key={header}>{header}</TableCell>)}
                    <ListingValueHeading sorted={sortByValue} onToggle={() => setSortByValue(previous => !previous)} />
                </TableRow></TableHead>
                <TableBody>{byListingValue(rows, sortByValue).map(row => <TableRow key={`${row.characterId}:${row.location}:${row.stackNumber}`}>
                    <TableCell component='th' scope='row' sx={{ fontWeight: 'normal' }}>{format.fill(text.results.stack, { item: row.itemName, quantity: row.quantity, id: row.itemId })}<Typography variant='caption' display='block'>
                        {row.characterName} · {locationLabel(row.location)} · {row.stockKnowledge} · {instant(row.stockObservedAt)}{row.stockSource && ` · ${row.stockSource}`}
                    </Typography></TableCell>
                    <TableCell>
                        {(!row.posting || row.decision === SellDecision.keep) && <>
                            <strong>{decisions[row.decision]}</strong><Typography variant='body2'>{row.reasons.join(' ')}</Typography>
                        </>}
                        {row.posting && <PostingRuleAdvice rule={row.posting} />}
                        {row.isBound && <Chip size='small' variant='outlined' label={text.results.bound} />}
                        {row.tradeWindowEndsAt && <Typography variant='body2'>{format.fill(text.results.tradeWindow, {
                            end: instant(row.tradeWindowEndsAt),
                        })}</Typography>}
                        {row.stock && <>
                            <StockSummary position={row.stock} sellQuantity={row.quantity} />
                            <StockDetails workspaceId={workspaceId} itemId={row.itemId} itemName={row.itemName} />
                        </>}
                    </TableCell>
                    <TableCell><PriceEvidence row={row} />{observedEvidence(row.itemId)}</TableCell>
                    <TableCell>{row.decision === SellDecision.keep ? text.results.notForSale : copper(row.proceedsCopper)}
                        {row.auctionUnitCopper != null && <Typography variant='caption' display='block'>{format.fill(text.results.askTarget, { price: copper(row.auctionUnitCopper) })}</Typography>}
                        {row.afterCutCopper != null && <Typography variant='caption' display='block'>{text.results.feeAssumption}</Typography>}
                        {row.afterCutCopper != null && <Typography variant='caption' display='block'>{format.fill(text.results.afterCut, { price: copper(row.afterCutCopper) })}</Typography>}
                        {row.evidenceExpiresAt != null && <Typography variant='caption' display='block'>{format.fill(text.results.expires, { time: instant(row.evidenceExpiresAt) })}</Typography>}
                    </TableCell>
                    <TableCell><ListingValueEvidence value={row.sellThroughValue} /></TableCell>
                </TableRow>)}</TableBody>
            </CardTable>
        </TableContainer>
    </Box>;
};
