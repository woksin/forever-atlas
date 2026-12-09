// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLink } from '../Design/AtlasLink';
import { QueryState } from '../Design/QueryState';
import { formatRelative } from '../Design/format';
import { useItemNames, type ItemNames } from '../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../Localization/useMessageFormat';
import type { MarketOption } from '../Market/MarketOption';
import { formatPrice } from '../Market/marketFormat';
import { SourcesForItem, type PriceSourceQuote } from '../Market/Prices/SourceComparison/SourceComparison';
import { WatchlistInMarket, type WatchlistEntry } from '../Market/Watchlist/Listing/Listing';
import { companionItemPath } from './companionRoutes';
import { companionText } from './companionText';
import './CompanionStrip.css';

const taggedForStrip = (entry: WatchlistEntry) =>
    entry.organization?.tags?.some(tag => tag.toLowerCase() === 'strip') ?? false;

const lastAsk = (quotes: PriceSourceQuote[], now: Date, showFixtures: boolean) => quotes
    .flatMap(quote => {
        const observed = quote.observedAt ? new Date(quote.observedAt) : undefined;
        const minimum = quote.isFixture ? showFixtures && quote.basis === 'Minimum ask' : quote.isMarketMinimum;
        return minimum && observed && observed <= now && quote.unitCopper != null && quote.unitCopper > 0
            ? [{ observed, copper: quote.unitCopper, source: quote.source, sample: quote.isFixture }] : [];
    })
    .sort((a, b) => b.observed.getTime() - a.observed.getTime())[0];

interface PriceScope {
    workspaceId: Guid;
    market: MarketOption;
    now: Date;
    isDemo: boolean;
}

const PinnedQuote = ({ workspaceId, market, now, isDemo, itemId, names }: PriceScope & { itemId: number; names: ItemNames }) => {
    const text = useTranslation(companionText);
    const format = useMessageFormat();
    const [query] = SourcesForItem.use({ marketKey: market.key, itemId, workspaceId: undefined });
    const ask = lastAsk(query.data, now, isDemo && market.isFixture);
    const name = names.get(itemId)?.name || format.fill(text.item, { id: itemId });
    return <li className='companion-strip__item'>
        <AtlasLink href={companionItemPath(itemId, workspaceId.toString(), market.key)} target='_blank' rel='noopener noreferrer'>{name}</AtlasLink>
        <QueryState {...query} hasData={query.hasData} isEmpty={!ask} emptyMessage={text.noAsk}>
            {ask && <p className='companion-strip__detail'>
                {format.fill(text.ask, { price: formatPrice(ask.copper, format.locale), age: formatRelative(ask.observed, now, format.locale) })}
                {' · '}{ask.source}{ask.sample && ` · ${text.sample}`}
            </p>}
        </QueryState>
    </li>;
};

export const CompanionPrices = (scope: PriceScope) => {
    const { workspaceId, market } = scope;
    const text = useTranslation(companionText);
    const [query] = WatchlistInMarket.use({ workspaceId, marketKey: market.key });
    const names = useItemNames(workspaceId);
    const pins = query.data.filter(entry => entry.workspaceId.toString() === workspaceId.toString() &&
        entry.marketKey === market.key && taggedForStrip(entry))
        .sort((a, b) => new Date(b.addedAt).getTime() - new Date(a.addedAt).getTime() || a.itemId - b.itemId)
        .slice(0, 3);
    return <section aria-labelledby='strip-prices' className='companion-strip__section'>
        <h2 id='strip-prices' className='companion-strip__heading'>{text.prices}</h2>
        <p className='companion-strip__detail'>{market.label}</p>
        <QueryState {...query} hasData={query.hasData} isEmpty={pins.length === 0} emptyMessage={text.pinHint}>
            <ul className='companion-strip__list'>
                {pins.map(pin => <PinnedQuote key={pin.itemId} {...scope} itemId={pin.itemId} names={names} />)}
            </ul>
        </QueryState>
    </section>;
};
