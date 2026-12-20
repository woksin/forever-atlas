// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link as RouterLink, useParams, useSearchParams } from 'react-router-dom';
import { Message } from '@cratis/components/Display';
import { BestUsePanel } from './BestUse/BestUsePanel';
import { useSelectedMarket } from './useSelectedMarket';
import { useMarketFormat } from './useMarketFormat';
import { BuyTimingPanel } from './Prices/BuyTiming/BuyTimingPanel';
import { CrossMarketPanel } from './Prices/CrossMarket/CrossMarketPanel';
import { InvestmentScenarioPanel } from './Investment/Simulation/InvestmentScenarioPanel';
import { ItemPriceSummary } from './Prices/Current/ItemPriceSummary';
import { ItemHistory } from './Prices/History/ItemHistory';
import { SourceComparisonPanel } from './Prices/SourceComparison/SourceComparisonPanel';
import { ItemAuctionOutcomes } from './Selling/Outcomes/AuctionOutcomePanel';
import { ItemPriceBands } from './Selling/PriceBands/PriceBandPanel';
import { ItemVendorFloor } from './Sources/VendorFloor/ItemVendorFloor';
import { AlertThresholdEditor } from './Watchlist/AlertThreshold/AlertThresholdEditor';
import { useWatchlist } from './Watchlist/Listing/useWatchlist';
import { WatchToggle } from './Watchlist/WatchToggle';
import { ItemCrafters } from '../Workshop/Crafting/Crafters/WhoCanCraftPanel';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import './MarketPage.css';

/** One item in one market scope: current price, history, depth, provider coverage and its watchlist alert. */
export const MarketItemPage = () => {
    const { text: marketLabels, format } = useMarketFormat();
    const text = marketLabels.itemPage;
    const { itemId: itemIdText } = useParams();
    const [params] = useSearchParams();
    const { selected: workspace } = useSelectedWorkspace();
    const { selected: market, isLoading, isFailed } = useSelectedMarket();
    const itemId = /^\d+$/.test(itemIdText ?? '') ? Number(itemIdText) : 0;
    const workspaceId = workspace?.id.toString();
    const watchlist = useWatchlist(workspaceId, market?.key);
    const watched = watchlist.find(item => item.itemId === itemId);
    const back = params.toString() ? `/market?${params.toString()}` : '/market';

    return (
        <section className='market-item-page'>
            <RouterLink to={back} className='market-item-page__back'>{text.back}</RouterLink>
            {itemId === 0 && <div role='alert'><Message severity='warn' text={text.invalidAddress} live={false} /></div>}
            {isFailed && <div role='alert'><Message severity='error' text={marketLabels.page.marketsFailed} live={false} /></div>}
            {!isFailed && !isLoading && !market && <p className='market-item-page__note'>{text.noData}</p>}
            {itemId > 0 && itemId <= 2147483647 && workspace && (
                <>
                    <ItemCrafters key={`craft:${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} />
                    <ItemVendorFloor key={`${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} />
                    <ItemAuctionOutcomes key={`outcomes:${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} isDemo={workspace.isDemo} />
                    <ItemPriceBands key={`price-bands:${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} isDemo={workspace.isDemo} />
                </>
            )}
            {itemId > 0 && itemId <= 2147483647 && workspace && market && <BestUsePanel
                key={`best-use:${workspace.id}:${market.key}:${itemId}`} workspaceId={workspace.id} marketKey={market.key} itemId={itemId} />}
            {itemId > 0 && itemId <= 2147483647 && workspace && <CrossMarketPanel
                key={`cross-market:${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} />}
            {itemId > 0 && market && (
                <>
                    {market.isFixture && <div role='alert'><Message severity='warn' text={format.fill(marketLabels.fixture.itemWarning, { market: market.label })} live={false} /></div>}
                    <ItemPriceSummary
                        marketKey={market.key}
                        itemWorkspaceId={market.isFixture || workspace?.isDemo ? undefined : workspace?.id}
                        itemId={itemId}
                        watched={watched}
                        actions={workspaceId
                            ? <WatchToggle workspaceId={workspaceId} marketKey={market.key} itemId={itemId} itemName={format.fill(text.fallbackName, { id: itemId })} isWatched={!!watched} />
                            : undefined}
                    >
                        {(observedAt, price) => (
                            <>
                                <InvestmentScenarioPanel
                                    key={`${market.key}:${itemId}:${price.providerId}`}
                                    price={price} requestedMarket={params.get('market')} isMarketSelectionFailed={isFailed} />
                                {workspaceId && watched && (
                                    <section aria-labelledby='alert-title'>
                                        <h2 id='alert-title' className='market-item-page__section-title'>{text.alertTitle}</h2>
                                        <AlertThresholdEditor
                                            key={`${market.key}-${itemId}`}
                                            workspaceId={workspaceId} marketKey={market.key} itemId={itemId}
                                            belowCopper={watched.alertBelowCopper} aboveCopper={watched.alertAboveCopper} />
                                    </section>
                                )}
                                <ItemHistory key={`${market.key}-${itemId}`} marketKey={market.key} itemId={itemId} latestObservedAt={observedAt}
                                    workspaceId={workspace?.id} />
                            </>
                        )}
                    </ItemPriceSummary>
                    {itemId <= 2147483647 && <>
                        <BuyTimingPanel key={`buy-timing:${market.key}:${market.isFixture}:${itemId}`}
                            marketKey={market.key} itemId={itemId} isFixture={market.isFixture} />
                        <SourceComparisonPanel key={`${market.key}:${workspaceId}:${itemId}`}
                            marketKey={market.key} itemId={itemId} workspaceId={workspace?.id} />
                    </>}
                </>
            )}
        </section>
    );
};
