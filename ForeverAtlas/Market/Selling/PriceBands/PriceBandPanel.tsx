// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useId } from 'react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { useSellLabels } from '../useSellLabels';
import { PriceBandsForItem, type ItemPriceBandHistory } from './PriceBands';
import '../Selling.css';

const BandTable = ({ data, titleId }: { data: ItemPriceBandHistory; titleId: string }) => {
    const { text: { priceBands: text, outcomes }, format, probability } = useSellLabels();
    const bounds = { lower: data.lowerPercent, upper: data.upperPercent };
    const labels: Record<string, string> = {
        below: format.fill(text.below, bounds), near: format.fill(text.near, bounds), above: format.fill(text.above, bounds),
    };

    return <NativeCardTable layout='scroll' aria-labelledby={titleId} regionClassName='sell-table-region'>
        <thead><tr>
            <th scope='col'>{text.band}</th>
            <th scope='col'>{text.observations}</th>
            <th scope='col' className='sell-table__end'>{text.sellThrough}</th>
        </tr></thead>
        <tbody>{data.bands.filter(row => row.historyDepth).map(row => <tr key={row.band}>
            <th scope='row'>{labels[row.band] ?? row.band}<PriceHistoryLabel depth={row.historyDepth} /></th>
            <td>{format.fill(outcomes.counts, { sold: row.sold, expired: row.expired, cancelled: row.cancelled, sample: row.sampleSize })}</td>
            <td className='sell-table__end'>{row.sellThrough != null ? probability(row.sellThrough)
                : format.fill(text.insufficient, { minimum: data.minimumOutcomes })}</td>
        </tr>)}</tbody>
    </NativeCardTable>;
};

/** Sell-through of one item by listing price against the market value then. Unmatched outcomes are counted, never placed. */
export const ItemPriceBands = ({ workspaceId, itemId, isDemo }: { workspaceId: Guid; itemId: number; isDemo: boolean }) => {
    const { text: { priceBands: text }, format } = useSellLabels();
    const [result] = PriceBandsForItem.when(!isDemo).use({ workspaceId, itemId });
    const titleId = useId();
    const data = result.data;

    return <section aria-labelledby={titleId} className='sell-section'>
        <h2 id={titleId} className='sell-title'>{text.title}</h2>
        {isDemo ? <p role='status' className='sell-secondary'>{text.demo}</p> : <QueryState {...result} hasData={result.hasData}>
            {!data?.outcomes ? <p role='status' className='sell-secondary'>{text.empty}</p> : <>
                <p className='sell-secondary'>
                    {format.fill(text.rule, { days: data.windowDays, hours: data.matchWindowHours })}
                </p>
                <p className='sell-secondary'>
                    {format.fill(text.reference, { hours: data.marketValueMaxAgeHours })} {text.partial}
                </p>
                {data.bands.some(row => row.historyDepth) && <BandTable data={data} titleId={titleId} />}
                <PriceHistoryLabel depth={data.warmingUpDepth} />
                <p className='sell-secondary'>
                    {format.fill(text.excluded, { unknown: data.priceUnknown, total: data.outcomes, noMarket: data.noMarketValue })}
                </p>
            </>}
        </QueryState>}
    </section>;
};
