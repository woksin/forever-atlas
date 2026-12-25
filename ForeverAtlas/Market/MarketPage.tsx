// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { EmptyState } from '../Design/EmptyState';
import { Tabs } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useItemNames } from '../Inventory/ItemCatalog/Listing/ItemLabel';
import { tableViewParam } from '../Layout/SavedViews/tableForSavedView';
import { ListingReview } from './Auctions/ListingReview/ListingReview';
import { listingReviewText } from './Auctions/ListingReview/listingReviewText';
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
import { AppraisalPanel } from './Appraisal/AppraisalPanel';
import { appraisalText } from './Appraisal/appraisalText';
import { AlertInbox } from './Watchlist/AlertInbox/AlertInbox';
import { useWatchlist } from './Watchlist/Listing/useWatchlist';
import { WatchToggle } from './Watchlist/WatchToggle';
import { ShoppingListImportPanel } from './ShoppingLists/Previewing/ShoppingListImportPanel';
import { WorkspaceWantedPanel } from './Watchlist/WantedPanel';
import { useScreenerWatchlist } from './Watchlist/ListingWantedItems/useWantedItems';
import { wantedText } from './Watchlist/wantedText';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { fillTemplate } from '../Localization/fillTemplate';
import { priceGameText } from './PriceGame/priceGameText';
import './MarketPage.css';

const fixtureProviderId = 'fixture';
const auctionatorScanProviderId = 'auctionator-scan';

enum MarketTab {
    Screener = 'screener',
    MyAuctions = 'my-auctions',
    ListingReview = 'listing-review',
    Sell = 'sell',
    Deals = 'deals',
    ScanCoach = 'scan-coach',
    Alerts = 'alerts',
    Wanted = 'wanted',
    Appraise = 'appraise',
    TradeChat = 'trade-chat',
    Portfolio = 'portfolio',
    Sources = 'sources',
    Index = 'index',
    HigherOrLower = 'higher-or-lower',
    Opportunities = 'opportunities',
}

const deepLinkedTabs = [MarketTab.Sources, MarketTab.Sell, MarketTab.Deals, MarketTab.ScanCoach, MarketTab.MyAuctions, MarketTab.ListingReview, MarketTab.Wanted, MarketTab.TradeChat, MarketTab.Opportunities];

const WorkspaceAuctions = ({ workspaceId }: { workspaceId?: string }) => {
    const { text } = useMarketFormat();
    const id = workspaceId ? Guid.parse(workspaceId) : undefined;
    const names = useItemNames(id);
    if (!id) return <EmptyState reason='noImport' section='market' message={text.page.selectWorkspaceListings} />;

    return <div key={workspaceId} className='market-page__auctions'>
        <RelistWorklistPanel workspaceId={id} names={names} />
        <MyAuctions workspaceId={id} names={names} />
    </div>;
};

/** Market terminal: the screener of one market scope and the health and policy of every source behind it. */
export const MarketPage = ({ opportunityId }: { opportunityId?: string } = {}) => {
    const { text: marketLabels } = useMarketFormat();
    const text = marketLabels.page;
    const wanted = useTranslation(wantedText);
    const review = useTranslation(listingReviewText);
    const { selected: workspace } = useSelectedWorkspace();
    const { markets, selected: market, lost: lostMarket, select, isLoading, isFailed } = useSelectedMarket();
    const [params, setParams] = useSearchParams();
    const navigate = useNavigate();
    const tradeChat = useTranslation(tradeChatText);
    const appraisal = useTranslation(appraisalText);
    const opportunity = useTranslation(opportunitiesText);
    const scanCoach = useTranslation(scanCoachText);
    const priceGame = useTranslation(priceGameText);
    const [scanCadenceHours, setScanCadenceHours] = useState(24);
    const requestedTab = opportunityId ? MarketTab.Opportunities : params.get('tab');
    const [selectedTab, setTab] = useState(() => deepLinkedTabs.find(tab => tab === requestedTab) ?? MarketTab.Screener);
    const linkedScreener = !opportunityId && requestedTab === MarketTab.Screener;
    const linkedWanted = !opportunityId && requestedTab === MarketTab.Wanted;
    const tab = linkedScreener ? MarketTab.Screener : linkedWanted ? MarketTab.Wanted : selectedTab;
    const selectTab = (next: MarketTab) => {
        if (next === MarketTab.Index || next === MarketTab.HigherOrLower) {
            navigate(`/market/${next}`);
            return;
        }
        setTab(next);
        if ((linkedScreener && next !== MarketTab.Screener) || (linkedWanted && next !== MarketTab.Wanted)) setParams(previous => {
            const query = new URLSearchParams(previous);
            query.delete('tab');
            if (linkedScreener) query.delete(tableViewParam);
            return query;
        });
    };
    const usesSelectedMarket = tab !== MarketTab.MyAuctions && tab !== MarketTab.ListingReview && tab !== MarketTab.Sell && tab !== MarketTab.Wanted && tab !== MarketTab.TradeChat;
    const workspaceId = workspace?.id.toString();
    const reviewNames = useItemNames(tab === MarketTab.ListingReview ? workspace?.id : undefined);
    const watchlist = useWatchlist(workspaceId, market?.key);
    const watchedIds = new Set(watchlist.map(item => item.itemId));
    const screenerWatchlist = useScreenerWatchlist(watchlist, workspace, tab === MarketTab.Screener ? market : undefined);
    const marks = usePrices(workspace?.id, market?.key).map(price => ({
        itemId: price.itemId, itemName: price.itemName, referenceCopper: price.referenceCopper, historyDepth: price.referenceHistoryDepth ?? undefined, observedAt: price.observedAt, isFixture: price.isFixture,
        askCopper: price.askCopper, latestAsk: price.latestAsk,
    }));

    return (
        <section className='market-page'>
            <UnscopedCharactersNotice workspaceId={workspace?.id} />
            <div className='market-page__header'>
                <h1 className='market-page__title'>{text.title}</h1>
                <MarketOpportunitiesLink />
                {usesSelectedMarket && (
                    <>
                        {market?.isFixture && <FixtureChip />}
                        <span className='market-page__spacer' />
                        {markets.length > 0 && <MarketSelector markets={markets} selected={market} onSelect={select} />}
                    </>
                )}
            </div>

            {usesSelectedMarket && lostMarket && <div role='status'><Message severity='info' text={fillTemplate(text.marketGone, lostMarket)} live={false} /></div>}
            {usesSelectedMarket && market?.isFixture && <div role='alert'><Message severity='warn' text={marketLabels.fixture.marketWarning} live={false} /></div>}

            {workspaceId && <MarketChangeFeed key={workspaceId} workspaceId={workspaceId} marketKey={market?.key} marketLoading={isLoading} />}

            <Tabs value={tab} onChange={value => selectTab(value as MarketTab)} aria-label={text.sections} pt={{ list: { className: 'market-page__tabs' } }} tabs={[
                { id: MarketTab.Screener, label: text.tabs.screener, content:
                    tab === MarketTab.Screener && (
                        <>
                            {isFailed && <div role='alert'><Message severity='error' text={text.marketsFailed} live={false} /></div>}
                            {!isFailed && !isLoading && !market && (
                                <div className='market-page__empty'>
                                    <p className='market-page__note'>
                                        {text.noData}
                                    </p>
                                    {workspace?.isDemo && <RefreshSourceButton local providerId={fixtureProviderId} label={text.loadFixture} busyLabel={text.loadingFixture} variant='contained' />}
                                </div>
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
                    ) },
                { id: MarketTab.MyAuctions, label: text.tabs.myAuctions, content:
                    tab === MarketTab.MyAuctions && <WorkspaceAuctions workspaceId={workspaceId} /> },
                { id: MarketTab.ListingReview, label: review.title, content:
                    tab === MarketTab.ListingReview && (workspace
                        ? <ListingReview key={workspaceId} workspaceId={workspace.id} names={reviewNames} />
                        : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceListings} />) },
                { id: MarketTab.Sell, label: text.tabs.sell, content:
                    tab === MarketTab.Sell && (workspace
                        ? <SellAdvisorPanel key={workspaceId} workspaceId={workspace.id} isDemo={workspace.isDemo} />
                        : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceSell} />) },
                { id: MarketTab.Deals, label: text.tabs.deals, content:
                    tab === MarketTab.Deals && (
                        market && workspace
                            ? <DealsPanel key={`${workspaceId}:${market.key}`} workspaceId={workspace.id} marketKey={market.key} />
                            : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceDeals} />
                    ) },
                { id: MarketTab.ScanCoach, label: scanCoach.tab, content:
                    tab === MarketTab.ScanCoach && (
                        market && workspace
                            ? <ScanCoachPanel key={`${workspaceId}:${market.key}`} workspaceId={workspace.id} marketKey={market.key}
                                cadenceHours={scanCadenceHours} onCadenceChange={setScanCadenceHours}
                                marketItemNames={new Map(marks.map(item => [item.itemId, item.itemName]))} />
                            : <EmptyState reason='noImport' section='market' message={scanCoach.selectScope} />
                    ) },
                { id: MarketTab.Alerts, label: text.tabs.alerts, content:
                    tab === MarketTab.Alerts && (
                        market && workspaceId
                            ? <AlertInbox key={`${workspaceId}:${market.key}`} workspaceId={workspaceId} marketKey={market.key} />
                            : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceAlerts} />
                    ) },
                { id: MarketTab.Wanted, label: wanted.title, content:
                    tab === MarketTab.Wanted && <div className='market-page__stack'>
                        <WorkspaceWantedPanel workspace={workspace} />
                        {workspace && !workspace.isDemo && <ShoppingListImportPanel key={workspaceId} workspaceId={workspace.id} markets={markets} />}
                    </div> },
                { id: MarketTab.Appraise, label: appraisal.title, content:
                    tab === MarketTab.Appraise && (market && workspace
                        ? <AppraisalPanel key={`${workspaceId}:${market.key}`} workspaceId={workspace.id} marketKey={market.key} isDemo={workspace.isDemo} />
                        : <EmptyState reason='noImport' section='market' message={appraisal.selectScope} />) },
                { id: MarketTab.TradeChat, label: tradeChat.title, content:
                    tab === MarketTab.TradeChat && (workspace && !workspace.isDemo
                        ? <TradeChatPanel key={workspaceId} workspaceId={workspace.id} />
                        : <EmptyState reason='noImport' section='market' message={tradeChat.selectWorkspace} />) },
                { id: MarketTab.Portfolio, label: text.tabs.portfolio, content:
                    tab === MarketTab.Portfolio && (
                        <div className='market-page__group'>
                            {!market || !workspaceId
                                ? <EmptyState reason='noImport' section='market' message={text.selectWorkspaceTrades} />
                                : (
                                    <>
                                        <section aria-labelledby='positions-title'>
                                            <h2 id='positions-title' className='market-page__section-title'>{text.positions}</h2>
                                            <PositionsTable workspaceId={workspaceId} marketKey={market.key} marks={marks} />
                                        </section>
                                        <section aria-labelledby='trade-title'>
                                            <h2 id='trade-title' className='market-page__section-title'>{text.recordTrade}</h2>
                                            <RecordTradeForm workspaceId={workspaceId} marketKey={market.key} items={marks} />
                                        </section>
                                    </>
                                )}
                            {workspace && <TradePerformancePanel key={workspace.id.toString()} workspaceId={workspace.id} isDemo={workspace.isDemo} />}
                        </div>
                    ) },
                { id: MarketTab.Sources, label: text.tabs.sources, content:
                    tab === MarketTab.Sources && (
                        <div className='market-page__group'>
                            <section aria-labelledby='source-coverage-title'>
                                <h2 id='source-coverage-title' className='market-page__section-title'>{text.sourceCoverage}</h2>
                                <PriceSourceCoverageTable key={`${market?.key}:${workspaceId}`} marketKey={market?.key} workspaceId={workspace?.id} />
                            </section>
                            <section aria-labelledby='source-preference-title'>
                                <h2 id='source-preference-title' className='market-page__section-title'>{text.sourceOrder}</h2>
                                {workspace ? <PriceSourceEditor key={workspaceId} workspaceId={workspace.id} />
                                    : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceOrder} />}
                            </section>
                            <section aria-labelledby='health-title'>
                                <h2 id='health-title' className='market-page__section-title'>{text.sourceHealth}</h2>
                                <SourceHealthPanel />
                            </section>
                            <section aria-labelledby='policy-title'>
                                <h2 id='policy-title' className='market-page__section-title'>{text.sourceRegistry}</h2>
                                <SourcePolicyList renderAction={(providerId, isFixture) => (
                                    providerId === auctionatorScanProviderId
                                        ? <AuctionatorScanImportPanel key={workspaceId} workspaceId={workspace?.id} />
                                        : <RefreshSourceButton local={isFixture} providerId={providerId} label={isFixture ? text.loadFixtureData : text.refreshNow} />
                                )} />
                            </section>
                            <section aria-labelledby='vendor-floor-title'>
                                <h2 id='vendor-floor-title' className='market-page__section-title'>{text.vendorFloor}</h2>
                                {workspace ? <VendorFloorSource key={workspace.id.toString()} workspaceId={workspace.id} />
                                    : <EmptyState reason='noImport' section='market' message={text.selectWorkspaceVendor} />}
                            </section>
                        </div>
                    ) },
                { id: MarketTab.Index, label: text.tabs.index, content: null },
                { id: MarketTab.HigherOrLower, label: priceGame.title, content: null },
                { id: MarketTab.Opportunities, label: opportunity.title, content:
                    tab === MarketTab.Opportunities && (market && workspace
                        ? <OpportunityScreener key={`${workspace.id}:${market.key}:${opportunityId ?? ''}:${params.get('v') ?? ''}`}
                            workspaceId={workspace.id} marketKey={market.key} candidateId={opportunityId} expectedVersion={params.get('v') ?? undefined} />
                        : <EmptyState reason='noImport' section='market' message={opportunity.selectScope} />) },
            ]} />
        </section>
    );
};
