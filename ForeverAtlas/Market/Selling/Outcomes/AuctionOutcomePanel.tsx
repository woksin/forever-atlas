// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import type { QueryResultWithState } from '@cratis/arc/queries';
import { QueryState } from '../../../Design/QueryState';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { FoldedSection } from '../../../Design/FoldedSection';
import { useSellLabels } from '../useSellLabels';
import { AuctionOutcomesInWorkspace, type AuctionOutcomeHistory, type ObservedItemOutcomes } from './Outcomes';
import '../Selling.css';

const VisibleRows = 50;

const OutcomeRow = ({ row, minimum }: { row: ObservedItemOutcomes; minimum: number }) => {
    const { text: { outcomes: text }, format, probability, outcomeSource } = useSellLabels();
    const item = row.itemId != null
        ? format.fill(text.withId, { item: row.itemName ?? text.item, id: row.itemId })
        : row.itemName;

    return <tr>
        <th scope='row'>
            {item}
            {row.itemId == null && <span className='sell-caption' data-secondary>{text.nameOnly}</span>}
        </th>
        <td>{format.fill(text.counts, { sold: row.sold, expired: row.expired, cancelled: row.cancelled, sample: row.sampleSize })}</td>
        <td>{outcomeSource(row)}</td>
        <td className='sell-table__end'>{probability(row.sellThrough)}</td>
        <td className='sell-table__end'>{row.expiryEstimate != null ? probability(row.expiryEstimate)
            : row.sampleSize < minimum ? text.insufficient : text.unconfirmedItem}</td>
    </tr>;
};

const OutcomeTable = ({ rows, minimum, titleId, folded }: { rows: ObservedItemOutcomes[]; minimum: number; titleId: string; folded: boolean }) => {
    const { text: { outcomes: text }, format } = useSellLabels();
    const visible = rows.slice(0, VisibleRows);
    return <>
        <NativeCardTable layout={folded ? 'brief' : 'scroll'} aria-labelledby={titleId} regionClassName='sell-table-region'>
            <thead><tr>
                <th scope='col'>{text.item}</th>
                <th scope='col'>{text.observations}</th>
                <th scope='col'>{text.sources}</th>
                <th scope='col' className='sell-table__end'>{text.sellThrough}</th>
                <th scope='col' className='sell-table__end'>{text.expiry}</th>
            </tr></thead>
            <tbody>{visible.map(row => <OutcomeRow key={row.key} row={row} minimum={minimum} />)}</tbody>
        </NativeCardTable>
        {rows.length > visible.length && <span className='sell-caption' data-secondary>
            {format.fill(text.limited, { shown: visible.length, total: rows.length })}
        </span>}
    </>;
};

const matchesItem = (term: string) => (row: ObservedItemOutcomes) =>
    !term || row.itemName?.toLowerCase().includes(term) || (row.itemId != null && String(row.itemId).includes(term));

export const AuctionOutcomePanel = ({ result, isDemo, term = '', folded = false }: {
    result: QueryResultWithState<AuctionOutcomeHistory>; isDemo: boolean; term?: string; folded?: boolean;
}) => {
    const [choice, onChoose] = useState<boolean>();
    const { text: { outcomes: text }, format } = useSellLabels();
    const titleId = useId();
    const data = result.data;
    const rows = (data?.rows ?? []).filter(matchesItem(term));

    const content = <>
        {isDemo ? <p role='status' className='sell-secondary'>{text.demo}</p> : <>
            <p className='sell-secondary'>{text.source}</p>
            <QueryState {...result} hasData={result.hasData}>
                {data?.windowDays != null && <p className='sell-secondary'>
                    {format.fill(text.window, { days: data.windowDays, minimum: data.minimumOutcomes })}
                </p>}
                <p className='sell-secondary'>{text.priceGap}</p>
                {rows.length === 0 ? <p role='status' className='sell-secondary'>{text.empty}</p>
                    : <OutcomeTable folded={folded} rows={rows} minimum={data.minimumOutcomes} titleId={titleId} />}
            </QueryState>
        </>}
    </>;
    // The demo never runs the query, so it has nothing to report as failed.
    const failed = !isDemo && (!result.isAuthorized || (!result.isSuccess && !result.isPerforming));
    return <section aria-labelledby={titleId} className='sell-section'>
        {folded ? <FoldedSection title={text.title} titleId={titleId} level='h2' choice={choice} onChoose={onChoose}
            hasData={!isDemo && !!data?.rows?.length} sign={failed ? 'problem' : undefined}>{content}</FoldedSection>
            : <><h2 id={titleId} className='sell-title'>{text.title}</h2>{content}</>}
    </section>;
};

export const ItemAuctionOutcomes = ({ workspaceId, itemId, isDemo }: { workspaceId: Guid; itemId: number; isDemo: boolean }) => {
    const [result] = AuctionOutcomesInWorkspace.when(!isDemo).use({ workspaceId, itemId });
    return <AuctionOutcomePanel result={result} isDemo={isDemo} />;
};
