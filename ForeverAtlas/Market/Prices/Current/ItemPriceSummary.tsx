// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { ItemPrice, PriceForItem } from './Current';
import { ReferencePrice } from './ReferencePrice';
import { AlertChip } from './AlertChip';
import { QueryState } from '../../../Design/QueryState';
import type { Guid } from '@cratis/fundamentals';
import { isItemIdLabel, ItemLabel, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ConfidenceChip, FixtureChip, FreshnessChip } from '../../MarketChips';
import { WatchedItem } from '../../WatchedItem';
import { WhereToGetIt } from '../../../Farming/LootLog/Listing/WhereToGetIt';
import { usePricesLabels } from '../usePricesLabels';
import { HeadlineCard } from '../../../Design/HeadlineCard';
import { formatRelative } from '../../../Design/format';
import { priceBasis, priceHeadline } from './priceHeadline';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import '../PricesViews.css';

export interface ItemPriceSummaryProps {
    marketKey: string;
    itemId: number;
    itemWorkspaceId?: Guid;
    watched?: WatchedItem;
    /** Controls rendered beside the title, such as the watch toggle. */
    actions?: ReactNode;
    /** The latest observation time and scoped price for dependent views. */
    children?: (observedAt: Date, price: ItemPrice) => ReactNode;
}

const Metric = ({ label, value, hint }: { label: string; value: ReactNode; hint: string }) => (
    <div className='prices-metric'>
        <div className='prices-muted-caption'>{label}</div>
        <div className='prices-metric__value'>{value}</div>
        <div className='prices-muted-caption'>{hint}</div>
    </div>
);

/** The one answer first: the market middle (or the current price when there is no middle) and what it rests on. */
const PriceHeadline = ({ price }: { price: ItemPrice }) => {
    const { text, format, price: formatPrice } = usePricesLabels();
    const headline = priceHeadline(price);
    const basis = priceBasis(price);
    const copy = text.summary.headline;
    return (
        <HeadlineCard
            ariaLabel={copy.ariaLabel}
            label={copy[headline.kind]}
            value={headline.kind === 'none' ? '—' : formatPrice(headline.copper)}
            basis={basis.kind === 'example' ? copy.basisExample
                : basis.kind === 'scan' ? format.fill(copy.basisScan, { time: formatRelative(basis.at, undefined, format.locale) })
                    : format.fill(copy.basisOther, { provider: price.providerId, factType: price.factType, time: formatRelative(basis.at, undefined, format.locale) })} />
    );
};

/** Live current price of one item in one market scope, with the method and evidence behind each number. */
export const ItemPriceSummary = ({ marketKey, itemId, watched, actions, children, itemWorkspaceId }: ItemPriceSummaryProps) => {
    const { text, format, price: formatPrice, quantity: formatQuantity, percent: formatPercent, dateTime: formatDateTime, categoryLabel, plainPercent } = usePricesLabels();
    const [result] = PriceForItem.when(!!marketKey && itemId > 0).use({ marketKey, itemId });
    const names = useItemNames(itemWorkspaceId);
    const price = result.data.find(price => price.marketKey === marketKey && price.itemId === itemId);

    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!price} emptyMessage={text.summary.neverObserved}>
            {price && (
                <div className='prices-summary'>
                    <div className='prices-summary__title-row'>
                        <h1 className='prices-summary__title'>{!price.isFixture && isItemIdLabel(itemId, price.itemName)
                            ? <ItemLabel itemId={itemId} names={names} fallback={price.itemName} />
                            : price.itemName}<EntityCardTrigger entity={{ kind: 'item', id: String(itemId) }} name={price.itemName} /></h1>
                        {price.isFixture && <FixtureChip />}
                        <FreshnessChip observedAt={price.observedAt} factType={price.factType} />
                        <ConfidenceChip confidence={price.confidence} />
                        <AlertChip askCopper={price.askCopper} watched={watched} />
                        {actions}
                    </div>
                    <PriceHeadline price={price} />
                    <p className='prices-text prices-muted'>
                        {format.fill(text.summary.details, {
                            category: categoryLabel(price.category), id: price.itemId, market: price.marketKey, provider: price.providerId, factType: price.factType,
                            observed: formatDateTime(price.observedAt), retrieved: formatDateTime(price.retrievedAt),
                        })}
                    </p>
                    <div className='prices-summary__metrics'>
                        <Metric label={text.summary.ask} value={price.askCopper == null ? text.screener.noneListed : formatPrice(price.askCopper)} hint={text.summary.askHint} />
                        <Metric label={text.summary.reference} value={<ReferencePrice price={price} />} hint={text.screener.columns.referenceCopper.hint} />
                        <Metric label={text.summary.nearAsk} value={formatQuantity(price.depthNearAskQuantity)} hint={text.summary.nearAskHint} />
                        <Metric label={text.summary.listed} value={formatQuantity(price.availableQuantity)} hint={format.fill(text.summary.listedHint, { count: formatQuantity(price.listings) })} />
                        <Metric label={text.summary.spread} value={formatPrice(price.spreadCopper)} hint={text.summary.spreadHint} />
                        <Metric label={text.summary.change} value={format.fill(text.summary.changeValue, { day: formatPercent(price.change24hPercent), week: formatPercent(price.change7dPercent) })} hint={text.summary.changeHint} />
                        <Metric label={text.summary.volatility} value={price.volatilityPercent == null ? '—' : plainPercent(price.volatilityPercent)} hint={text.summary.volatilityHint} />
                    </div>
                    <span className='prices-muted-caption'>{text.summary.dashNote}</span>
                    {itemWorkspaceId && <WhereToGetIt key={itemId} workspaceId={itemWorkspaceId} itemId={itemId} />}
                    {children?.(price.observedAt, price)}
                </div>
            )}
        </QueryState>
    );
};
