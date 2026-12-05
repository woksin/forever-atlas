// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Link as RouterLink, useParams, useSearchParams } from 'react-router-dom';
import { Alert, Box, Button, Typography } from '@mui/material';
import { useSelectedMarket } from './useSelectedMarket';
import { useMarketFormat } from './useMarketFormat';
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
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Button component={RouterLink} to={back} sx={{ alignSelf: 'flex-start' }}>{text.back}</Button>
            {itemId === 0 && <Alert severity='warning'>{text.invalidAddress}</Alert>}
            {isFailed && <Alert severity='error'>{marketLabels.page.marketsFailed}</Alert>}
            {!isFailed && !isLoading && !market && <Typography color='text.secondary'>{text.noData}</Typography>}
            {itemId > 0 && itemId <= 2147483647 && workspace && (
                <>
                    <ItemCrafters key={`craft:${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} />
                    <ItemVendorFloor key={`${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} />
                    <ItemAuctionOutcomes key={`outcomes:${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} isDemo={workspace.isDemo} />
                    <ItemPriceBands key={`price-bands:${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} isDemo={workspace.isDemo} />
                </>
            )}
            {itemId > 0 && itemId <= 2147483647 && workspace && <CrossMarketPanel
                key={`cross-market:${workspace.id}:${itemId}`} workspaceId={workspace.id} itemId={itemId} />}
            {itemId > 0 && market && (
                <>
                    {market.isFixture && <Alert severity='warning'>{format.fill(marketLabels.fixture.itemWarning, { market: market.label })}</Alert>}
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
                                    <Box component='section' aria-labelledby='alert-title'>
                                        <Typography id='alert-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.alertTitle}</Typography>
                                        <AlertThresholdEditor
                                            key={`${market.key}-${itemId}`}
                                            workspaceId={workspaceId} marketKey={market.key} itemId={itemId}
                                            belowCopper={watched.alertBelowCopper} aboveCopper={watched.alertAboveCopper} />
                                    </Box>
                                )}
                                <ItemHistory key={`${market.key}-${itemId}`} marketKey={market.key} itemId={itemId} latestObservedAt={observedAt}
                                    workspaceId={workspace?.id} />
                            </>
                        )}
                    </ItemPriceSummary>
                    {itemId <= 2147483647 && <SourceComparisonPanel key={`${market.key}:${workspaceId}:${itemId}`}
                        marketKey={market.key} itemId={itemId} workspaceId={workspace?.id} />}
                </>
            )}
        </Box>
    );
};
