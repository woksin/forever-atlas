// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { postingRuleText } from '../PostingRules/postingRuleText';
import { PostingRuleAdvice } from '../PostingRules/PostingRuleAdvice';

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { Guid } from '@cratis/fundamentals';
import { useState, type ReactNode } from 'react';
import { Button } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { useSellLabels } from '../useSellLabels';
import { byListingValue, ListingValueEvidence, ListingValueHeadingCell } from '../ListingValues/ListingValueEvidence';
import { SellAdvice } from './Advisor';
import { SellDecision } from './SellDecision';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { StockDetails, StockSummary } from '../../../Inventory/Stock/Claims/StockEvidence';
import { translateNote } from '../../../Localization/translateNote';
import { sellReasonText } from './sellReasonText';
import '../Selling.css';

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
    timestamp(row.stockObservedAt), row.stockKnowledge, row.stockSource, row.market, csvDecisions[row.decision], row.reasons.map(reason => reason.text).join('; '), row.auction?.isFixture,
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
    return <p className='sell-text'>{format.fill(text.results.proceeds, { amount: bigCopper(totals.real), unknown: totals.unknown })}
        {totals.fixture > 0n && format.fill(text.results.fixtureProceeds, { amount: bigCopper(totals.fixture) })}
        {rows.some(row => row.decision === SellDecision.post && row.proceedsCopper != null) && ` · ${text.results.feeAssumption}`}</p>;
};

const PriceEvidence = ({ row }: { row: SellAdvice }) => {
    const { text, format, copper, instant, confidenceLabel } = useSellLabels();
    return <>
        {row.auction ? <>
            {row.auction.isFixture && <Tag severity='warn' value={text.results.fixture} />}
            <p className='sell-text'>{format.fill(text.results.askReference, { ask: copper(row.auction.askCopper), reference: copper(row.auction.referenceCopper), method: row.auction.referenceMethod })}</p>
            <PriceHistoryLabel depth={row.auction.historyDepth} />
            <span className='sell-caption'>{format.fill(text.results.provenance, {
                market: row.market ?? '', provider: row.auction.provider, factType: row.auction.factType,
                confidence: confidenceLabel(row.auction.confidence), time: instant(row.auction.observedAt),
            })}</span>
        </> : <p className='sell-text'>{row.market ? format.fill(text.results.pricesUnknownMarket, { market: row.market }) : text.results.pricesUnknown}</p>}
        <p className='sell-text'>{row.fees
            ? format.fill(text.results.fees, { percent: format.number(row.fees.cutBasisPoints / 100, 2), deposit: copper(row.fees.depositCopper), source: row.fees.source === 'workspace-assumptions' ? text.results.feeAssumption : row.fees.source, time: instant(row.fees.recordedAt) })
            : text.results.feesUnknown}</p>
        <p className='sell-text'>{row.vendor
            ? format.fill(text.results.vendor, { price: copper(row.vendor.unitCopper), source: row.vendor.source, time: instant(row.vendor.recordedAt) })
            : text.results.vendorUnknown}</p>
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
    const reasonCatalog = useTranslation(sellReasonText);
    const [sortByValue, setSortByValue] = useState(false);
    const decisions = {
        [SellDecision.keep]: text.decision.keep, [SellDecision.post]: text.decision.post, [SellDecision.vendor]: text.decision.vendor, [SellDecision.unknown]: text.decision.unknown,
    };
    const headings = [text.results.headings.stack, text.results.headings.advice, text.results.headings.prices, text.results.headings.proceeds];
    return <div className='sell-section'>
        <div className='sell-row sell-row--wide'>
            <ExportNotice audience={ExportAudience.Private} />
            <Proceeds rows={rows} /><Button variant='outline' onClick={() => downloadCsv(rows)}>{text.results.exportCsv}</Button>
        </div>
        {rows.some(row => row.posting) && <p className='sell-text'>{posting.baseline}</p>}
        <NativeCardTable layout='scroll' aria-label={text.results.tableLabel} regionClassName='sell-table-region'>
                <thead><tr>
                    {headings.map(header => <th key={header} scope='col'>{header}</th>)}
                    <ListingValueHeadingCell sorted={sortByValue} onToggle={() => setSortByValue(previous => !previous)} />
                </tr></thead>
                <tbody>{byListingValue(rows, sortByValue).map(row => <tr key={`${row.characterId}:${row.location}:${row.stackNumber}`}>
                    <th scope='row'>{format.fill(text.results.stack, { item: row.itemName, quantity: row.quantity, id: row.itemId })}<span className='sell-caption'>
                        {row.characterName} · {locationLabel(row.location)} · {row.stockKnowledge} · {instant(row.stockObservedAt)}{row.stockSource && ` · ${row.stockSource}`}
                    </span></th>
                    <td>
                        {(!row.posting || row.decision === SellDecision.keep) && <>
                            <strong>{decisions[row.decision]}</strong><p className='sell-text'>{row.reasons.map(reason => translateNote(reason, reasonCatalog)).join(' ')}</p>
                        </>}
                        {row.posting && <PostingRuleAdvice rule={row.posting} />}
                        {row.isBound && <Tag severity='secondary' value={text.results.bound} />}
                        {row.tradeWindowEndsAt && <p className='sell-text'>{format.fill(text.results.tradeWindow, {
                            end: instant(row.tradeWindowEndsAt),
                        })}</p>}
                        {row.stock && <>
                            <StockSummary position={row.stock} sellQuantity={row.quantity} />
                            <StockDetails workspaceId={workspaceId} itemId={row.itemId} itemName={row.itemName} />
                        </>}
                    </td>
                    <td><PriceEvidence row={row} />{observedEvidence(row.itemId)}</td>
                    <td>{row.decision === SellDecision.keep ? text.results.notForSale : copper(row.proceedsCopper)}
                        {row.auctionUnitCopper != null && <span className='sell-caption'>{format.fill(text.results.askTarget, { price: copper(row.auctionUnitCopper) })}</span>}
                        {row.afterCutCopper != null && <span className='sell-caption'>{text.results.feeAssumption}</span>}
                        {row.afterCutCopper != null && <span className='sell-caption'>{format.fill(text.results.afterCut, { price: copper(row.afterCutCopper) })}</span>}
                        {row.evidenceExpiresAt != null && <span className='sell-caption'>{format.fill(text.results.expires, { time: instant(row.evidenceExpiresAt) })}</span>}
                    </td>
                    <td><ListingValueEvidence value={row.sellThroughValue} /></td>
                </tr>)}</tbody>
        </NativeCardTable>
    </div>;
};
