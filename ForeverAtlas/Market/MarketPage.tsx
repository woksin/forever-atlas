// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { EmptyState } from '../Design/EmptyState';
import { Alert, Box, Stack, Tab, Tabs, Typography } from '@mui/material';
import { Link, useSearchParams } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useItemNames } from '../Inventory/ItemCatalog/Listing/ItemLabel';
import { tableViewParam } from '../Layout/SavedViews/tableForSavedView';
import { MyAuctions } from './Auctions/Monitoring/MyAuctions';
import { RelistWorklistPanel } from './Auctions/RelistWorklist/RelistWorklistPanel';
import { MarketChangeFeed } from './ChangeFeed/MarketChangeFeed';
import { DealsPanel } from './Deals/DealsPanel';
import { MarketOpportunitiesLink } from './Opportunities/Lab/PriceGapLab';
import { opportunitiesText } from './Opportunities/opportunitiesText';
import { OpportunityScreener } from './Opportunities/Screener/OpportunityScreener';
import { MarketSelector } from './MarketSelector';
import { UnscopedCharactersNotice } from './UnscopedCharactersNotice';
import { FixtureChip } from './MarketChips';
import { useSelectedMarket } from './useSelectedMarket';
import { useMarketFormat } from './useMarketFormat';
import { PositionsTable } from './Portfolio/Positions/PositionsTable';
import { TradePerformancePanel } from './Portfolio/TradePerformance/TradePerformancePanel';
import { RecordTradeForm } from './Portfolio/Trading/RecordTradeForm';
import { MarketScreener } from './Prices/Current/MarketScreener';
import { usePrices } from './Prices/Current/usePrices';
import { ScanCoachPanel } from './ScanCoach/Checklist/ScanCoachPanel';
import { scanCoachText } from './ScanCoach/Checklist/scanCoachText';
import { SellAdvisorPanel } from './Selling/SellAdvisorPanel';
import { TradeChatPanel } from './TradeChat/TradeChatPanel';
import { tradeChatText } from './TradeChat/tradeChatText';
import { PriceSourceCoverageTable } from './Sources/Coverage/PriceSourceCoverageTable';
import { SourceHealthPanel } from './Sources/Health/SourceHealthPanel';
import { PriceSourceEditor } from './Sources/Preferences/PriceSourceEditor';
import { RefreshSourceButton } from './Sources/Refreshing/RefreshSourceButton';
import { AuctionatorScanImportPanel } from './Sources/ScanImporting/AuctionatorScanImportPanel';
import { SourcePolicyList } from './Sources/Registry/SourcePolicyList';
import { VendorFloorSource } from './Sources/VendorFloor/VendorFloorSource';
import { WatchlistGroupsPanel } from './Watchlist/Groups/WatchlistGroupsPanel';
import { AddWatchlistEntry } from './Watchlist/Adding/AddWatchlistEntry';
import { AlertInbox } from './Watchlist/AlertInbox/AlertInbox';
import { useWatchlist } from './Watchlist/Listing/useWatchlist';
import { WatchToggle } from './Watchlist/WatchToggle';
import { ShoppingListImportPanel } from './ShoppingLists/Previewing/ShoppingListImportPanel';
import { WorkspaceWantedPanel } from './Watchlist/WantedPanel';
import { useScreenerWatchlist } from './Watchlist/ListingWantedItems/useWantedItems';
import { wantedText } from './Watchlist/wantedText';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';

const fixtureProviderId = 'fixture';
const auctionatorScanProviderId = 'auctionator-scan';

enum MarketTab {
    Screener = 'screener',
    MyAuctions = 'my-auctions',
    Sell = 'sell',
    Deals = 'deals',
    ScanCoach = 'scan-coach',
    Alerts = 'alerts',
    Wanted = 'wanted',
    TradeChat = 'trade-chat',
    Portfolio = 'portfolio',
    Sources = 'sources',
    Index = 'index',
    Opportunities = 'opportunities',
}

const deepLinkedTabs = [MarketTab.Sources, MarketTab.Sell, MarketTab.Deals, MarketTab.ScanCoach, MarketTab.MyAuctions, MarketTab.Wanted, MarketTab.TradeChat, MarketTab.Opportunities];

const WorkspaceAuctions = ({ workspaceId }: { workspaceId?: string }) => {
    const { text } = useMarketFormat();
    const id = workspaceId ? Guid.parse(workspaceId) : undefined;
    const names = useItemNames(id);
    if (!id) return <EmptyState reason='noImport' section='market' message={text.page.selectWorkspaceListings} />;

    return <Stack key={workspaceId} spacing={3} sx={{ minWidth: 0 }}>
        <RelistWorklistPanel workspaceId={id} names={names} />
        <MyAuctions workspaceId={id} names={names} />
    </Stack>;
};

/** Market terminal: the screener of one market scope and the health and policy of every source behind it. */
export const MarketPage = ({ opportunityId }: { opportunityId?: string } = {}) => {
    const { text: marketLabels } = useMarketFormat();
    const text = marketLabels.page;
    const wanted = useTranslation(wantedText);
    const { selected: workspace } = useSelectedWorkspace();
    const { markets, selected: market, select, isLoading, isFailed } = useSelectedMarket();
    const [params, setParams] = useSearchParams();
    const tradeChat = useTranslation(tradeChatText);
    const opportunity = useTranslation(opportunitiesText);
    const scanCoach = useTranslation(scanCoachText);
    const [scanCadenceHours, setScanCadenceHours] = useState(24);
    const requestedTab = opportunityId ? MarketTab.Opportunities : params.get('tab');
    const [selectedTab, setTab] = useState(() => deepLinkedTabs.find(tab => tab === requestedTab) ?? MarketTab.Screener);
    const linkedScreener = !opportunityId && requestedTab === MarketTab.Screener;
    const tab = linkedScreener ? MarketTab.Screener : selectedTab;
    const selectTab = (next: MarketTab) => {
        if (next === MarketTab.Index) return;
        setTab(next);
        if (linkedScreener && next !== MarketTab.Screener) setParams(previous => {
            const query = new URLSearchParams(previous);
            query.delete('tab');
            query.delete(tableViewParam);
            return query;
        });
    };
    const usesSelectedMarket = tab !== MarketTab.MyAuctions && tab !== MarketTab.Sell && tab !== MarketTab.Wanted && tab !== MarketTab.TradeChat;
    const workspaceId = workspace?.id.toString();
    const watchlist = useWatchlist(workspaceId, market?.key);
    const watchedIds = new Set(watchlist.map(item => item.itemId));
    const screenerWatchlist = useScreenerWatchlist(watchlist, workspace, tab === MarketTab.Screener ? market : undefined);
    const marks = usePrices(workspace?.id, market?.key).map(price => ({
        itemId: price.itemId, itemName: price.itemName, referenceCopper: price.referenceCopper, historyDepth: price.referenceHistoryDepth ?? undefined, observedAt: price.observedAt, isFixture: price.isFixture,
    }));

    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <UnscopedCharactersNotice workspaceId={workspace?.id} />
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, flexWrap: 'wrap' }}>
                <Typography variant='h1' component='h1'>{text.title}</Typography>
                <MarketOpportunitiesLink />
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
                    {marketLabels.fixture.marketWarning}
                </Alert>
            )}

            {workspaceId && <MarketChangeFeed key={workspaceId} workspaceId={workspaceId} marketKey={market?.key} marketLoading={isLoading} />}

            <Tabs variant='scrollable' value={tab} onChange={(_, next: MarketTab) => selectTab(next)} aria-label={text.sections}>
                <Tab value={MarketTab.Screener} label={text.tabs.screener} />
                <Tab value={MarketTab.MyAuctions} label={text.tabs.myAuctions} />
                <Tab value={MarketTab.Sell} label={text.tabs.sell} />
                <Tab value={MarketTab.Deals} label={text.tabs.deals} />
                <Tab value={MarketTab.ScanCoach} label={scanCoach.tab} />
                <Tab value={MarketTab.Alerts} label={text.tabs.alerts} />
                <Tab value={MarketTab.Wanted} label={wanted.title} />
                <Tab value={MarketTab.TradeChat} label={tradeChat.title} />
                <Tab value={MarketTab.Portfolio} label={text.tabs.portfolio} />
                <Tab value={MarketTab.Sources} label={text.tabs.sources} />
                <Tab value={MarketTab.Index} label={text.tabs.index} component={Link} to='/market/index' />
                <Tab value={MarketTab.Opportunities} label={opportunity.title} />
            </Tabs>

            {tab === MarketTab.Screener && (
                <>
                    {isFailed && <Alert severity='error'>{text.marketsFailed}</Alert>}
                    {!isFailed && !isLoading && !market && (
                        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, maxWidth: 640 }}>
                            <Typography color='text.secondary'>
                                {text.noData}
                            </Typography>
                            {workspace?.isDemo && <RefreshSourceButton local providerId={fixtureProviderId} label={text.loadFixture} busyLabel={text.loadingFixture} variant='contained' />}
                        </Box>
                    )}
                    {market && workspace && (
                        <MarketScreener
                            workspaceId={workspace.id}
                            marketKey={market.key}
                            itemWorkspaceId={market.isFixture || workspace?.isDemo ? undefined : workspace?.id}
                            watchlist={screenerWatchlist}
                            addWatchlistEntry={market.isFixture === workspace.isDemo && <>
                                <AddWatchlistEntry key={`entry:${workspaceId}:${market.key}`} workspaceId={workspace.id} marketKey={market.key} watchedIds={watchedIds} />
                                <WatchlistGroupsPanel key={`groups:${workspaceId}:${market.key}`} workspaceId={workspace.id} marketKey={market.key} />
                            </>}
                            renderWatch={workspaceId ? (itemId, itemName) => (
                                <WatchToggle workspaceId={workspaceId} marketKey={market.key} itemId={itemId} itemName={itemName} isWatched={watchedIds.has(itemId)} />
                            ) : undefined}
                        />
                    )}
                </>
            )}

            {tab === MarketTab.Opportunities && (market && workspace
                ? <OpportunityScreener key={`${workspace.id}:${market.key}:${opportunityId ?? ''}:${params.get('v') ?? ''}`}
                    workspaceId={workspace.id} marketKey={market.key} candidateId={opportunityId} expectedVersion={params.get('v') ?? undefined} />
                : <EmptyState reason='noImport' section='market' message={opportunity.selectScope} />)}

            {tab === MarketTab.MyAuctions && <WorkspaceAuctions workspaceId={workspaceId} />}

            {tab === MarketTab.Sell && (workspace
                ? <SellAdvisorPanel key={workspaceId} workspaceId={workspace.id} isDemo={workspace.isDemo} />
                : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceSell} />)}

            {tab === MarketTab.Deals && (
                market && workspace
                    ? <DealsPanel key={`${workspaceId}:${market.key}`} workspaceId={workspace.id} marketKey={market.key} />
                    : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceDeals} />
            )}

            {tab === MarketTab.ScanCoach && (
                market && workspace
                    ? <ScanCoachPanel key={`${workspaceId}:${market.key}`} workspaceId={workspace.id} marketKey={market.key}
                        cadenceHours={scanCadenceHours} onCadenceChange={setScanCadenceHours}
                        marketItemNames={new Map(marks.map(item => [item.itemId, item.itemName]))} />
                    : <EmptyState reason='noImport' section='market' message={scanCoach.selectScope} />
            )}

            {tab === MarketTab.Alerts && (
                market && workspaceId
                    ? <AlertInbox key={`${workspaceId}:${market.key}`} workspaceId={workspaceId} marketKey={market.key} />
                    : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceAlerts} />
            )}

            {tab === MarketTab.Wanted && <Stack spacing={2}>
                <WorkspaceWantedPanel workspace={workspace} />
                {workspace && !workspace.isDemo && <ShoppingListImportPanel key={workspaceId} workspaceId={workspace.id} markets={markets} />}
            </Stack>}

            {tab === MarketTab.TradeChat && (workspace && !workspace.isDemo
                ? <TradeChatPanel key={workspaceId} workspaceId={workspace.id} />
                : <EmptyState reason='noImport' section='market' message={tradeChat.selectWorkspace} />)}

            {tab === MarketTab.Portfolio && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
                    {!market || !workspaceId
                        ? <EmptyState reason='noImport' section='market' message={text.selectWorkspaceTrades} />
                        : (
                            <>
                                <Box component='section' aria-labelledby='positions-title'>
                                    <Typography id='positions-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.positions}</Typography>
                                    <PositionsTable workspaceId={workspaceId} marketKey={market.key} marks={marks} />
                                </Box>
                                <Box component='section' aria-labelledby='trade-title'>
                                    <Typography id='trade-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.recordTrade}</Typography>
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
                        <Typography id='source-coverage-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.sourceCoverage}</Typography>
                        <PriceSourceCoverageTable key={`${market?.key}:${workspaceId}`} marketKey={market?.key} workspaceId={workspace?.id} />
                    </Box>
                    <Box component='section' aria-labelledby='source-preference-title'>
                        <Typography id='source-preference-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.sourceOrder}</Typography>
                        {workspace ? <PriceSourceEditor key={workspaceId} workspaceId={workspace.id} />
                            : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceOrder} />}
                    </Box>
                    <Box component='section' aria-labelledby='health-title'>
                        <Typography id='health-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.sourceHealth}</Typography>
                        <SourceHealthPanel />
                    </Box>
                    <Box component='section' aria-labelledby='policy-title'>
                        <Typography id='policy-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.sourceRegistry}</Typography>
                        <SourcePolicyList renderAction={(providerId, isFixture) => (
                            providerId === auctionatorScanProviderId
                                ? <AuctionatorScanImportPanel key={workspaceId} workspaceId={workspace?.id} />
                                : <RefreshSourceButton local={isFixture} providerId={providerId} label={isFixture ? text.loadFixtureData : text.refreshNow} />
                        )} />
                    </Box>
                    <Box component='section' aria-labelledby='vendor-floor-title'>
                        <Typography id='vendor-floor-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.vendorFloor}</Typography>
                        {workspace ? <VendorFloorSource key={workspace.id.toString()} workspaceId={workspace.id} />
                            : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceVendor} />}
                    </Box>
                </Box>
            )}
        </Box>
    );
};
