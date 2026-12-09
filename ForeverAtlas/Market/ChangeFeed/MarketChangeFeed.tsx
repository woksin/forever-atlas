// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { formatRange } from '../../Design/evidence';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { QueryState } from '../../Design/QueryState';
import { ItemLabel, useItemNames, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FixtureChip } from '../MarketChips';
import { useMarketFormat } from '../useMarketFormat';
import { ChangesSinceMarketOpened, type MarketChange, type MarketChangeObservation } from './ChangeFeed';
import { changeFeedText } from './changeFeedText';
import { useMarketVisit } from './useMarketVisit';
import './MarketChangeFeed.css';

const useFeedFormat = () => {
    const text = useTranslation(changeFeedText);
    const { format, price, relative } = useMarketFormat();
    const copper = (value: string) => Number.isSafeInteger(Number(value)) ? price(Number(value)) : `${BigInt(value).toLocaleString(format.locale)}c`;
    return { text, format, copper, relative };
};

const ChangeRow = ({ row, names }: { row: MarketChange; names: ItemNames }) => {
    const { text, format, copper, relative } = useFeedFormat();
    const kind = row.kind as keyof typeof text.kinds;
    const observation = (point: MarketChangeObservation, before: boolean) => {
        const value = kind === 'SourceStale' ? (before ? text.notStale : text.stale)
            : point.value == null ? text.unknown
            : kind === 'AskOutsideRange' ? format.fill(text.minimumAsk, { price: copper(point.value) })
            : format.fill(text.units, { units: BigInt(point.value).toLocaleString(format.locale) });
        return <>
            <div>{value}</div>
            <small className='change-feed__caption' title={format.dateTime(point.observedAt)}>
                {format.fill(text.observed, { age: relative(point.observedAt) })}
            </small>
            {point.snapshotId && <small className='change-feed__caption change-feed__snapshot'>
                {format.fill(text.snapshot, { id: point.snapshotId })}
            </small>}
        </>;
    };
    const evidence = row.range ? format.fill(text.range, {
        range: formatRange(copper(row.range.lowCopper), copper(row.range.highCopper), format.locale),
        samples: row.range.samples, age: relative(row.range.firstObservedAt),
    }) : row.resetReferenceCopper != null ? format.fill(text.reference, { price: copper(row.resetReferenceCopper) })
        : row.staleAfterHours != null ? format.fill(text.staleLimit, { hours: row.staleAfterHours })
        : kind === 'DepthThinned' ? text.depth : text.unknown;
    return <tr>
        <th scope='row'>
            {row.itemId != null && <div><ItemLabel itemId={row.itemId} names={names} /></div>}
            <div>{text.kinds[kind] ?? text.unknown}</div>
            <small className='change-feed__caption' title={format.dateTime(row.changedAt)}>{relative(row.changedAt)}</small>
        </th>
        <td>{observation(row.before, true)}</td>
        <td>{observation(row.after, false)}</td>
        <td>
            <div>{row.source}</div>
            <small className='change-feed__caption'>{evidence}</small>
        </td>
    </tr>;
};

const MarketChanges = ({ workspaceId, marketKey, previousOpen, currentOpen }: {
    workspaceId: Guid; marketKey: string; previousOpen: string; currentOpen: string;
}) => {
    const { text, format } = useFeedFormat();
    const names = useItemNames(workspaceId);
    const [result] = ChangesSinceMarketOpened.use({ workspaceId, marketKey, previousOpen, currentOpen });
    const data = result.isReady && result.hasData ? result.data : undefined;
    const rows = data?.rows ?? [];
    return <QueryState {...result} hasData={result.hasData}>
        <div className='change-feed__stack'>
            {data?.isUnavailable && <div role='alert'><Message severity='info' text={text.unavailable} live={false} /></div>}
            {data?.from && <p className='change-feed__note'>{format.fill(text.since, { from: format.instant(data.from) })}</p>}
            {data?.isFixture && <FixtureChip />}
            {data?.isLimited && <div role='alert'><Message severity='info' text={text.limited} live={false} /></div>}
            {data && !data.isUnavailable && rows.length === 0 && <p role='status' className='change-feed__note'>{text.empty}</p>}
            {rows.length > 0 && <NativeCardTable aria-label={text.title} layout='scroll' regionClassName='change-feed__region'>
                <thead><tr>{[text.change, text.before, text.after, text.evidence].map(label =>
                    <th key={label} scope='col'>{label}</th>)}</tr></thead>
                <tbody>{rows.map(row => <ChangeRow key={`${row.kind}/${row.itemId}/${row.source}/${row.changedAt}`} row={row} names={names} />)}</tbody>
            </NativeCardTable>}
        </div>
    </QueryState>;
};

export const MarketChangeFeed = ({ workspaceId, marketKey, marketLoading }: { workspaceId: string; marketKey?: string; marketLoading: boolean }) => {
    const text = useTranslation(changeFeedText);
    const workspace = useMemo(() => Guid.parse(workspaceId), [workspaceId]);
    const visit = useMarketVisit(workspaceId);
    if (marketLoading && !marketKey) return null;
    return <details open className='change-feed'>
        <summary>
            <h2 className='change-feed__title'>{text.title}</h2>
        </summary>
        <div className='change-feed__details'>
            {!visit.previous ? <p className='change-feed__note'>{text.firstOpen}</p>
                : !marketKey ? <p className='change-feed__note'>{text.noMarket}</p>
                : <MarketChanges key={marketKey} workspaceId={workspace} marketKey={marketKey} previousOpen={visit.previous} currentOpen={visit.current} />}
        </div>
    </details>;
};
