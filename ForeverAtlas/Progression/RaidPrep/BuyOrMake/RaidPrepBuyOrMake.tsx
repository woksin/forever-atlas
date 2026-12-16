// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { NumberInput } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useDebounced } from '../../../Design/useDebounced';
import { FixtureChip } from '../../../Market/MarketChips';
import { useMarketFormat } from '../../../Market/useMarketFormat';
import { CompareRaidPrepCosts, type BuyOrMakeRow, type ComparisonPrice } from './BuyOrMake';
import { CheaperOption } from './CheaperOption';
import { buyOrMakeText } from './buyOrMakeText';

type Assignment = { workspaceId: Guid; assignmentId: Guid };
const maximumQuantity = 50_000_000;

const useComparisonLabels = () => ({ labels: useTranslation(buyOrMakeText), ...useMarketFormat() });
type ComparisonLabels = ReturnType<typeof useComparisonLabels>;

const priceLabel = (quote: ComparisonPrice | undefined, { labels, format, price }: ComparisonLabels) => {
    if (!quote) return labels.cannotPrice;
    const label = quote.vendorBundle
        ? format.fill(labels.vendor, { price: price(quote.copper), count: quote.vendorBundle })
        : format.fill(labels.ask, { price: price(quote.copper), source: quote.source });
    if (!quote.observedAt) return label;
    return [label, quote.vendorBundle ? quote.source : '', format.instant(quote.observedAt)].filter(Boolean).join(' · ');
};

const Estimate = ({ item, copy }: { item: BuyOrMakeRow; copy: ComparisonLabels }) => {
    const { labels, format, price } = copy;
    const total = (copper?: number) => copper == null ? labels.cannotPrice : price(copper);
    const cheaper = <>{' · '}<strong>{labels.cheaper}</strong></>;
    return <>
        <p className='raid-prep-body'>{format.fill(labels.buy, { total: total(item.buyCopper) })}
            {item.cheaper === CheaperOption.buy && cheaper}
            {item.ask && <> · {priceLabel(item.ask, copy)}</>}
        </p>
        <p className='raid-prep-body'>{format.fill(labels.make, { crafter: item.crafter, total: total(item.makeCopper) })}
            {item.cheaper === CheaperOption.make && cheaper}
        </p>
        {item.reagents.length > 0 && <details>
            <summary>{labels.reagents}</summary>
            <ul className='raid-prep-list'>{item.reagents.map(reagent => <li key={reagent.itemId}>
                {format.fill(labels.reagentNeed, { name: reagent.name ?? format.fill(labels.itemId, { id: reagent.itemId }),
                    needed: reagent.needed, held: reagent.held })} · {priceLabel(reagent.price, copy)}
            </li>)}</ul>
        </details>}
    </>;
};

type EstimateProps = { item: BuyOrMakeRow; assignment: Assignment; copy: ComparisonLabels };

const AdjustedEstimate = ({ item, assignment, copy, count }: EstimateProps & { count: number }) => {
    const debounced = useDebounced(String(count), 300);
    const ready = debounced === String(count);
    const [result] = CompareRaidPrepCosts.when(ready).use({ ...assignment, itemId: item.itemId, quantity: count });
    const current = result.data?.items?.[0];
    const updated = current?.quantity === count ? current : undefined;
    if (!ready) return <p className='raid-prep-body'>{copy.labels.updating}</p>;
    return <QueryState {...result} hasData={!!updated} isEmpty={!updated} emptyMessage={copy.labels.unavailable}>
        {updated && <Estimate item={updated} copy={copy} />}
    </QueryState>;
};

const validCount = (count: number | null): count is number =>
    count !== null && Number.isInteger(count) && count >= 1 && count <= maximumQuantity;

const EditableEstimate = ({ item, assignment, copy }: EstimateProps) => {
    const inputId = useId();
    const [count, setCount] = useState<number | null>(item.quantity);
    const invalid = !validCount(count);
    const { labels, format } = copy;
    return <li className='raid-prep-stack raid-prep-stack--tight'>
        <strong>{item.name}</strong>
        <div className='raid-prep-row raid-prep-row--center'>
            <label htmlFor={inputId}>{format.fill(labels.count, { item: item.name })}</label>
            <NumberInput id={inputId} min={1} max={maximumQuantity} useGrouping={false} maximumFractionDigits={0}
                value={count} onChange={setCount} invalid={invalid} aria-describedby={invalid ? `${inputId}-error` : undefined} />
        </div>
        <div aria-live='polite' className='raid-prep-stack raid-prep-stack--tight'>
            {invalid ? <small id={`${inputId}-error`}>{format.fill(labels.invalidCount, { max: maximumQuantity })}</small>
                : count === item.quantity ? <Estimate item={item} copy={copy} />
                    : <AdjustedEstimate item={item} assignment={assignment} copy={copy} count={count} />}
        </div>
    </li>;
};

const Comparison = ({ assignment, copy }: { assignment: Assignment; copy: ComparisonLabels }) => {
    const { labels } = copy;
    const [result] = CompareRaidPrepCosts.use(assignment);
    const rows = result.data?.items ?? [];
    return <div className='raid-prep-stack raid-prep-stack--small'>
        <p className='raid-prep-body'>{labels.scope}</p>
        <p className='raid-prep-body'>{labels.stockRule}</p>
        <p className='raid-prep-body'>{labels.basis}</p>
        <QueryState {...result} hasData={rows.length > 0} isEmpty={rows.length === 0}
            emptyMessage={result.data?.items ? labels.empty : labels.unavailable}>
            {result.data?.isDemo && <FixtureChip />}
            <ul className='raid-prep-list raid-prep-stack raid-prep-stack--small'>
                {rows.map(item => <EditableEstimate key={item.itemId} item={item} assignment={assignment} copy={copy} />)}
            </ul>
        </QueryState>
    </div>;
};

export const RaidPrepBuyOrMake = (assignment: Assignment) => {
    const copy = useComparisonLabels();
    const [started, setStarted] = useState(false);
    return <details onToggle={event => { if (event.currentTarget.open) setStarted(true); }}>
        <summary>{copy.labels.title}</summary>
        {started && <Comparison assignment={assignment} copy={copy} />}
    </details>;
};
