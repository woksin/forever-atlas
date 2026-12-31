// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { Tag } from '@cratis/components/Display';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { Guid } from '@cratis/fundamentals';
import { PositionsInMarket } from './Positions';
import { ReferenceMark } from '../ReferenceMark';
import { QueryState } from '../../../Design/QueryState';
import { FreshnessChip } from '../../MarketChips';
import { absenceEvidence } from '../../Watchlist/lastSeen';
import { usePortfolioLabels } from '../usePortfolioLabels';
import '../Portfolio.css';

export interface PositionsTableProps {
    workspaceId: string;
    marketKey: string;
    marks: ReferenceMark[];
}

const Signed = ({ copper }: { copper?: number }) => {
    const { text, price: formatPrice } = usePortfolioLabels();
    return (
        <span className='portfolio-signed' data-sign={copper == null || copper === 0 ? undefined : copper > 0 ? 'positive' : 'negative'}>
            {copper == null ? text.common.unknown : `${copper > 0 ? '+' : ''}${formatPrice(copper)}`}
        </span>
    );
};

/**
 * Positions built from manual trade entries. Realized profit is a fact from those entries; the unrealized mark is an estimate
 * against a reference price and is kept in separate columns and a separate total.
 */
export const PositionsTable = ({ workspaceId, marketKey, marks }: PositionsTableProps) => {
    const { text, format, price: formatPrice, quantity: formatQuantity, dateTime } = usePortfolioLabels();
    const labels = text.positions;
    const [result] = PositionsInMarket.use({ workspaceId: Guid.parse(workspaceId), marketKey });
    const markOf = new Map(marks.map(mark => [mark.itemId, mark]));
    /** The sentence for a held item the latest scan did not list; undefined when it is listed. */
    const absenceOf = (mark?: ReferenceMark) => {
        const evidence = absenceEvidence(mark?.observedAt ? { askCopper: mark.askCopper, observedAt: mark.observedAt, latestAsk: mark.latestAsk } : undefined);
        if (evidence.kind === 'never') return labels.neverSeen;
        if (evidence.kind === 'listed') return undefined;
        return evidence.lastSeen
            ? format.fill(labels.notListedLastSeen, { time: dateTime(evidence.scannedAt), date: dateTime(evidence.lastSeen.at), price: formatPrice(evidence.lastSeen.copper) })
            : format.fill(labels.notListed, { time: dateTime(evidence.scannedAt) });
    };
    const rows = [...result.data].sort((a, b) => a.itemName.localeCompare(b.itemName)).map(position => {
        const mark = markOf.get(position.itemId);
        const held = position.quantity > 0;
        // Per-row presentation arithmetic in whole copper. Without a reference the mark is unknown, never zero.
        const markValue = held && mark?.referenceCopper != null ? position.quantity * mark.referenceCopper : undefined;
        return { position, mark, held, markValue, unrealized: markValue === undefined ? undefined : markValue - position.costBasisCopper };
    });

    const realizedTotal = rows.reduce((sum, row) => sum + row.position.realizedProfitCopper, 0);
    const basisTotal = rows.reduce((sum, row) => sum + row.position.costBasisCopper, 0);
    const heldRows = rows.filter(row => row.held);
    const unmarked = heldRows.filter(row => row.unrealized === undefined).length;
    const unrealizedKnown = heldRows.reduce((sum, row) => sum + (row.unrealized ?? 0), 0);
    const anyFixture = heldRows.some(row => row.mark?.isFixture);

    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={rows.length === 0} emptyMessage={labels.empty}>
            <div className='portfolio-section'>
                <div className='portfolio-cards'>
                    <div className='portfolio-card'>
                        <span className='portfolio-caption'>{labels.realizedTitle}</span>
                        <div className='portfolio-card__value'><Signed copper={realizedTotal} /></div>
                        <span className='portfolio-caption'>{labels.realizedNote}</span>
                    </div>
                    <div className='portfolio-card'>
                        <span className='portfolio-caption'>{labels.capitalTitle}</span>
                        <div className='portfolio-card__value'>{formatPrice(basisTotal)}</div>
                        <span className='portfolio-caption'>{labels.capitalNote}</span>
                    </div>
                    <div className='portfolio-card'>
                        <div className='portfolio-row'>
                            <span className='portfolio-caption'>{labels.unrealizedTitle}</span>
                            <Tag severity='secondary' value={labels.estimate} />
                            {anyFixture && <Tag severity='warn' value={labels.fixturePrices} />}
                        </div>
                        <div className='portfolio-card__value'>{heldRows.length === 0 ? '—' : unmarked === heldRows.length ? text.common.unknown : <Signed copper={unrealizedKnown} />}</div>
                        <span className='portfolio-caption'>
                            {labels.unrealizedNote}
                            {unmarked > 0 && unmarked < heldRows.length ? format.fill(labels.excludes, { count: unmarked }) : ''}
                        </span>
                    </div>
                </div>
                <NativeCardTable layout='brief' aria-label={labels.tableLabel} regionClassName='portfolio-table-region'>
                    <thead>
                        <tr>
                            <th scope='col'>{labels.headings.item}</th>
                            <th scope='col' className='portfolio-table__end'>{labels.headings.held}</th>
                            <th scope='col' className='portfolio-table__end'>{labels.headings.averageCost}</th>
                            <th scope='col' className='portfolio-table__end'>{labels.headings.costBasis}</th>
                            <th scope='col' className='portfolio-table__end'>{labels.headings.realized}</th>
                            <th scope='col' className='portfolio-table__end'>{labels.headings.reference}</th>
                            <th scope='col' className='portfolio-table__end'>{labels.headings.unrealized}</th>
                            <th scope='col'>{labels.headings.referenceAge}</th>
                            <th scope='col' className='portfolio-table__end'>{labels.headings.boughtSold}</th>
                            <th scope='col' className='portfolio-table__end'>{labels.headings.fees}</th>
                        </tr>
                    </thead>
                    <tbody>
                        {rows.map(({ position, mark, held, unrealized }) => (
                            <tr key={position.id.toString()}>
                                <th scope='row'>{position.itemName} <span className='portfolio-caption portfolio-caption--inline'>#{position.itemId}</span></th>
                                <td className='portfolio-table__end portfolio-table__numeric'>{formatQuantity(position.quantity)}</td>
                                <td className='portfolio-table__end portfolio-table__numeric'>{held ? formatPrice(Math.round(position.costBasisCopper / position.quantity)) : '—'}</td>
                                <td className='portfolio-table__end portfolio-table__numeric'>{held ? formatPrice(position.costBasisCopper) : '—'}</td>
                                <td className='portfolio-table__end'><Signed copper={position.realizedProfitCopper} /></td>
                                <td className='portfolio-table__end portfolio-table__numeric'>{held ? <>{mark?.referenceCopper != null ? formatPrice(mark.referenceCopper) : absenceOf(mark) ?? text.common.unknown}<PriceHistoryLabel depth={mark?.historyDepth} />{mark?.referenceCopper != null && absenceOf(mark) && <span className='portfolio-caption'>{absenceOf(mark)}</span>}</> : '—'}</td>
                                <td className='portfolio-table__end'>{held ? <Signed copper={unrealized} /> : '—'}</td>
                                <td>{held && mark?.referenceCopper != null ? <FreshnessChip observedAt={mark.observedAt} /> : '—'}</td>
                                <td className='portfolio-table__end portfolio-table__numeric'>{format.fill(labels.boughtSoldValue, { bought: formatQuantity(position.boughtQuantity), sold: formatQuantity(position.soldQuantity) })}</td>
                                <td className='portfolio-table__end portfolio-table__numeric'>{formatPrice(position.totalFeesCopper)}</td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
                <span className='portfolio-caption'>{labels.method}</span>
            </div>
        </QueryState>
    );
};
