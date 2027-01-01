// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { KnowledgeChip, Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ItemLabel, itemName, useItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { useInventoryLabels } from '../../useInventoryLabels';
import { StockAgeForWorkspace, type StockAgeRow } from './Reviewing';
import { StockAgeDetail } from './StockAgeDetail';
import { stockAgeText } from './stockAgeText';
import '../../inventory.css';

const pageSize = 50;

interface StockAgePanelProps {
    workspaceId: Guid;
    renderBands: (itemId: number) => ReactNode;
}

const AgeEvidence = ({ row }: { row: StockAgeRow }) => {
    const text = useTranslation(stockAgeText);
    const format = useMessageFormat();
    const hours = row.unchangedHours;
    const age = hours == null ? text.unknownAge : hours === 0 ? text.underHour : hours < 24
        ? format.fill(text.hours, { count: hours }) : format.fill(text.days, { count: Math.floor(hours / 24) });
    return <>
        <p className='inventory-body'>{age}</p>
        <div className='inventory-row inventory-row--tight'>
            <KnowledgeChip knowledge={row.knowledge} />
            {row.isPartial && <span className='inventory-caption inventory-caption--plain'>{text.partial}</span>}
        </div>
        <div className='inventory-caption'>
            {row.source || text.unknownSource} · {row.observedAt ? format.instant(row.observedAt) : text.unknownDate}
        </div>
    </>;
};

const StockEstimate = ({ row }: { row: StockAgeRow }) => {
    const text = useTranslation(stockAgeText);
    const format = useMessageFormat();
    const value = row.estimate;
    return <>
        <Money copper={value?.totalCopper} />
        {value && <>
            <div className='inventory-caption'>
                {format.parts(text.valuation, { quantity: format.number(value.pricedQuantity), unit: <Money copper={value.unitCopper} /> })}
            </div>
            <div className='inventory-caption'>
                {format.fill(text.priceEvidence, { market: value.market, provider: value.provider, at: format.instant(value.observedAt) })}
            </div>
        </>}
    </>;
};

const StockAgeView = ({ workspaceId, renderBands }: StockAgePanelProps) => {
    const text = useTranslation(stockAgeText);
    const { format, qty, locationLabel } = useInventoryLabels();
    const [offset, setOffset] = useState(0);
    const [selected, select] = useState<StockAgeRow>();
    const [result] = StockAgeForWorkspace.use({ workspaceId, offset });
    const data = result.data[0];
    const page = data?.workspaceId?.toString() === workspaceId.toString() ? data : undefined;
    const names = useItemNames(page?.isDemo ? undefined : workspaceId);
    const picked = selected && page?.rows.find(row => row.itemId === selected.itemId && row.location === selected.location &&
        row.characterId.toString() === selected.characterId.toString());
    return <div className='inventory-grid'>
        <p className='inventory-body inventory-secondary'>{text.note}</p>
        <p className='inventory-body inventory-secondary'>{page?.isDemo ? text.demo : text.estimateNote}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={!page?.rows.length} emptyMessage={text.empty}>
            {page && <>
                <NativeCardTable layout='brief' observeRows aria-label={text.title}>
                    <thead><tr>{text.columns.map(column => <th scope='col' key={column}>{column}</th>)}</tr></thead>
                    <tbody>{page.rows.map(row => {
                        const label = <ItemLabel itemId={row.itemId} names={names} fallback={row.itemName ?? undefined} />;
                        const location = locationLabel(row.location);
                        const name = itemName(row.itemId, names, row.itemName ?? undefined);
                        return <tr key={`${row.characterId.toString()}:${row.location}:${row.itemId}`}>
                            <th scope='row'>
                                {page.isDemo ? label : <Button size='small' variant='link' onClick={() => select(row)} aria-haspopup='dialog'
                                    aria-label={format.fill(text.inspect, { item: name, character: row.characterName, location })}>{label}</Button>}
                            </th>
                            <td>{row.characterName} · {location}</td>
                            <td>{row.isPartial ? format.fill(text.atLeast, { count: qty(row.quantity) }) : qty(row.quantity)}</td>
                            <td><AgeEvidence row={row} /></td>
                            <td><StockEstimate row={row} /></td>
                        </tr>;
                    })}</tbody>
                </NativeCardTable>
                <div className='inventory-row'>
                    <p role='status' className='inventory-body inventory-secondary'>
                        {format.fill(text.showing, { from: page.offset + 1, to: page.offset + page.rows.length, total: page.total })}
                    </p>
                    <Button size='small' variant='ghost' disabled={result.isPerforming || page.offset === 0}
                        onClick={() => setOffset(Math.max(0, page.offset - pageSize))}>{text.previous}</Button>
                    <Button size='small' variant='ghost' disabled={result.isPerforming || page.offset + page.rows.length >= page.total}
                        onClick={() => setOffset(page.offset + pageSize)}>{text.next}</Button>
                </div>
            </>}
        </QueryState>
        {picked && !page?.isDemo && <StockAgeDetail workspaceId={workspaceId} row={picked}
            label={itemName(picked.itemId, names, picked.itemName ?? undefined)} close={() => select(undefined)} renderBands={renderBands} />}
    </div>;
};

export const StockAgePanel = (props: StockAgePanelProps) => {
    const text = useTranslation(stockAgeText);
    const [expanded, setExpanded] = useState(false);
    return <details className='inventory-disclosure' open={expanded} onToggle={event => setExpanded(event.currentTarget.open)}>
        <summary className='inventory-disclosure__summary'><span className='inventory-heading'>{text.title}</span></summary>
        {expanded && <div className='inventory-disclosure__body'><StockAgeView {...props} /></div>}
    </details>;
};
