// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Tab, Tabs, Typography } from '@mui/material';
import { Link, useSearchParams } from 'react-router-dom';
import { MyAuctions } from './Auctions/Monitoring/MyAuctions';
import { DealsPanel } from './Deals/DealsPanel';
import { MarketSelector } from './MarketSelector';
import { FixtureChip } from './MarketChips';
import { useSelectedMarket } from './useSelectedMarket';
import { PositionsTable } from './Portfolio/Positions/PositionsTable';
import { TradePerformancePanel } from './Portfolio/TradePerformance/TradePerformancePanel';
import { RecordTradeForm } from './Portfolio/Trading/RecordTradeForm';
import { MarketScreener } from './Prices/Current/MarketScreener';
import { usePrices } from './Prices/Current/usePrices';
import { SellAdvisorPanel } from './Selling/SellAdvisorPanel';
import { PriceSourceCoverageTable } from './Sources/Coverage/PriceSourceCoverageTable';
import { SourceHealthPanel } from './Sources/Health/SourceHealthPanel';
import { PriceSourceEditor } from './Sources/Preferences/PriceSourceEditor';
import { RefreshSourceButton } from './Sources/Refreshing/RefreshSourceButton';
import { AuctionatorScanImportPanel } from './Sources/ScanImporting/AuctionatorScanImportPanel';
import { SourcePolicyList } from './Sources/Registry/SourcePolicyList';
import { VendorFloorSource } from './Sources/VendorFloor/VendorFloorSource';
import { AlertInbox } from './Watchlist/AlertInbox/AlertInbox';
import { useWatchlist } from './Watchlist/Listing/useWatchlist';
import { WatchToggle } from './Watchlist/WatchToggle';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';

const fixtureProviderId = 'fixture';
const auctionatorScanProviderId = 'auctionator-scan';

enum MarketTab {
    Screener = 'screener',
    MyAuctions = 'my-auctions',
    Sell = 'sell',
    Deals = 'deals',
    Alerts = 'alerts',
    Portfolio = 'portfolio',
    Sources = 'sources',
    Index = 'index',
}

const WorkspaceAuctions = ({ workspaceId }: { workspaceId?: string }) => workspaceId
    ? <MyAuctions key={workspaceId} workspaceId={workspaceId} />
    : <Typography color='text.secondary'>Select a workspace to view your listings.</Typography>;

/** Market terminal: the screener of one market scope and the health and policy of every source behind it. */
export const MarketPage = () => {
    const { selected: workspace } = useSelectedWorkspace();
    const { markets, selected: market, select, isLoading, isFailed } = useSelectedMarket();
    const [params] = useSearchParams();
    const requestedTab = params.get('tab');
    const [tab, setTab] = useState(requestedTab === MarketTab.Sources || requestedTab === MarketTab.Sell || requestedTab === MarketTab.Deals ? requestedTab : MarketTab.Screener);
    const usesSelectedMarket = tab !== MarketTab.MyAuctions && tab !== MarketTab.Sell;
    const workspaceId = workspace?.id.toString();
    const watchlist = useWatchlist(workspaceId, market?.key);
    const watchedIds = new Set(watchlist.map(item => item.itemId));
    const marks = usePrices(market?.key).map(price => ({
        itemId: price.itemId, itemName: price.itemName, referenceCopper: price.referenceCopper, observedAt: price.observedAt, isFixture: price.isFixture,
    }));

    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, flexWrap: 'wrap' }}>
                <Typography variant='h1' component='h1'>Market</Typography>
                {usesSelectedMarket && (
                    <>
                        {market?.isFixture && <FixtureChip />}
                        <Box sx={{ flex: 1 }} />
                        {markets.length > 0 && <MarketSelector markets={markets} selected={market} onSelect={select} />}
                    </>
                )}
            </Box>

            {usesSelectedMarket && market?.isFixture && (
                <Alert severity='warning'>
                    This market is synthetic fixture data generated inside the application. The prices are invented and say nothing about a real auction house.
                </Alert>
            )}

            <Tabs variant='scrollable' value={tab} onChange={(_, next: MarketTab) => next !== MarketTab.Index && setTab(next)} aria-label='Market sections'>
                <Tab value={MarketTab.Screener} label='Screener' />
                <Tab value={MarketTab.MyAuctions} label='My auctions' />
                <Tab value={MarketTab.Sell} label='Sell or keep' />
                <Tab value={MarketTab.Deals} label='Deals' />
                <Tab value={MarketTab.Alerts} label='Watchlist alerts' />
                <Tab value={MarketTab.Portfolio} label='Portfolio' />
                <Tab value={MarketTab.Sources} label='Sources' />
                <Tab value={MarketTab.Index} label='Index' component={Link} to='/market/index' />
            </Tabs>

            {tab === MarketTab.Screener && (
                <>
                    {isFailed && <Alert severity='error'>The markets could not be loaded. Try again shortly.</Alert>}
                    {!isFailed && !isLoading && !market && (
                        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, maxWidth: 640 }}>
                            <Typography color='text.secondary'>
                                No market data has been loaded. No third-party market source is enabled. You can import your own Auctionator scan from the Sources tab,
                                or load the built-in offline fixture: synthetic prices for a demo market, clearly labelled wherever they appear.
                            </Typography>
                            <RefreshSourceButton providerId={fixtureProviderId} label='Load fixture market data' busyLabel='Loading fixture…' variant='contained' />
                        </Box>
                    )}
                    {market && (
                        <MarketScreener
                            marketKey={market.key}
                            itemWorkspaceId={market.isFixture || workspace?.isDemo ? undefined : workspace?.id}
                            watchlist={watchlist}
                            renderWatch={workspaceId ? (itemId, itemName) => (
                                <WatchToggle workspaceId={workspaceId} marketKey={market.key} itemId={itemId} itemName={itemName} isWatched={watchedIds.has(itemId)} />
                            ) : undefined}
                        />
                    )}
                </>
            )}

            {tab === MarketTab.MyAuctions && <WorkspaceAuctions workspaceId={workspaceId} />}

            {tab === MarketTab.Sell && (workspace
                ? <SellAdvisorPanel key={workspaceId} workspaceId={workspace.id} />
                : <Typography color='text.secondary'>Select a workspace to see sell or keep advice.</Typography>)}

            {tab === MarketTab.Deals && (
                market && workspace
                    ? <DealsPanel key={`${workspaceId}:${market.key}`} workspaceId={workspace.id} marketKey={market.key} />
                    : <Typography color='text.secondary'>Select a workspace and load market data to see deals from your scans.</Typography>
            )}

            {tab === MarketTab.Alerts && (
                market && workspaceId
                    ? <AlertInbox key={`${workspaceId}:${market.key}`} workspaceId={workspaceId} marketKey={market.key} />
                    : <Typography color='text.secondary'>Select a workspace and market to view watchlist alerts.</Typography>
            )}

            {tab === MarketTab.Portfolio && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
                    {!market || !workspaceId
                        ? <Typography color='text.secondary'>Select a workspace and load market data to record trades.</Typography>
                        : (
                            <>
                                <Box component='section' aria-labelledby='positions-title'>
                                    <Typography id='positions-title' variant='h6' component='h2' sx={{ mb: 1 }}>Positions</Typography>
                                    <PositionsTable workspaceId={workspaceId} marketKey={market.key} marks={marks} />
                                </Box>
                                <Box component='section' aria-labelledby='trade-title'>
                                    <Typography id='trade-title' variant='h6' component='h2' sx={{ mb: 1 }}>Record a trade</Typography>
                                    <RecordTradeForm workspaceId={workspaceId} marketKey={market.key} items={marks} />
                                </Box>
                            </>
                        )}
                    {workspace && <TradePerformancePanel key={workspace.id.toString()} workspaceId={workspace.id} isDemo={workspace.isDemo} />}
                </Box>
            )}

            {tab === MarketTab.Sources && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
                    <Box component='section' aria-labelledby='source-coverage-title'>
                        <Typography id='source-coverage-title' variant='h6' component='h2' sx={{ mb: 1 }}>Price source coverage</Typography>
                        <PriceSourceCoverageTable key={`${market?.key}:${workspaceId}`} marketKey={market?.key} workspaceId={workspace?.id} />
                    </Box>
                    <Box component='section' aria-labelledby='source-preference-title'>
                        <Typography id='source-preference-title' variant='h6' component='h2' sx={{ mb: 1 }}>Workspace price source order</Typography>
                        {workspace ? <PriceSourceEditor key={workspaceId} workspaceId={workspace.id} />
                            : <Typography color='text.secondary'>Select a workspace to edit its price source order.</Typography>}
                    </Box>
                    <Box component='section' aria-labelledby='health-title'>
                        <Typography id='health-title' variant='h6' component='h2' sx={{ mb: 1 }}>Source health</Typography>
                        <SourceHealthPanel />
                    </Box>
                    <Box component='section' aria-labelledby='policy-title'>
                        <Typography id='policy-title' variant='h6' component='h2' sx={{ mb: 1 }}>Source registry and policy</Typography>
                        <SourcePolicyList renderAction={(providerId, isFixture) => (
                            providerId === auctionatorScanProviderId
                                ? <AuctionatorScanImportPanel />
                                : <RefreshSourceButton providerId={providerId} label={isFixture ? 'Load or extend fixture data' : 'Refresh now'} />
                        )} />
                    </Box>
                    <Box component='section' aria-labelledby='vendor-floor-title'>
                        <Typography id='vendor-floor-title' variant='h6' component='h2' sx={{ mb: 1 }}>Vendor floor · item catalog</Typography>
                        {workspace ? <VendorFloorSource key={workspace.id.toString()} workspaceId={workspace.id} />
                            : <Typography color='text.secondary'>Select a workspace to view observed vendor prices.</Typography>}
                    </Box>
                </Box>
            )}
        </Box>
    );
};
