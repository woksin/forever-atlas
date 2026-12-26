// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect, type ReactNode } from 'react';
import { Tabs } from '@cratis/components/Common';
import { useLocation, useNavigate } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { useCurrentInView } from '../../Design/useCurrentInView';
import { fillTemplate } from '../../Localization/fillTemplate';
import { appraisalText } from '../Appraisal/appraisalText';
import { listingReviewText } from '../Auctions/ListingReview/listingReviewText';
import { opportunitiesText } from '../Opportunities/opportunitiesText';
import { priceGameText } from '../PriceGame/priceGameText';
import { scanCoachText } from '../ScanCoach/Checklist/scanCoachText';
import { tradeChatText } from '../TradeChat/tradeChatText';
import { useMarketFormat } from '../useMarketFormat';
import { wantedText } from '../Watchlist/wantedText';
import { groupOf, MarketGroup, marketGroups, marketLocation, MarketTab, tabsIn, tabToOpen } from './marketTabs';
import './MarketNavigation.css';

type Row = 'groups' | 'items';

/** Outside the component, so it lasts while the player moves between the Market pages. A reload forgets it. */
const lastOpen: Partial<Record<MarketGroup, MarketTab>> = {};

/**
 * Choosing a row item can lead to another page, which mounts its own rows. This puts the keyboard focus back
 * on the current item of the row it came from, once the tabs have appeared.
 */
const useRestoredFocus = (row: Row) => {
    const { state } = useLocation();
    const wanted = (state as { marketRow?: Row } | null)?.marketRow === row;
    return useCallback((holder: HTMLElement | null) => {
        if (!holder || !wanted) return;
        const focus = () => {
            const tab = holder.querySelector<HTMLElement>('[role="tab"][aria-selected="true"]');
            tab?.focus({ preventScroll: true });
            return !!tab;
        };
        if (focus()) return;
        const observer = new MutationObserver(() => { if (focus()) observer.disconnect(); });
        observer.observe(holder, { subtree: true, childList: true });
        return () => observer.disconnect();
    // No dependencies: it runs when the holder mounts, so a later state change never moves the focus.
    }, []);
};

/** The two rows of Market: the groups, and the pages of the current group when it has more than one. */
export const MarketNavigation = ({ current, children }: { current: MarketTab; children: ReactNode }) => {
    const { text: { page } } = useMarketFormat();
    const appraisal = useTranslation(appraisalText);
    const review = useTranslation(listingReviewText);
    const opportunity = useTranslation(opportunitiesText);
    const priceGame = useTranslation(priceGameText);
    const scanCoach = useTranslation(scanCoachText);
    const tradeChat = useTranslation(tradeChatText);
    const wanted = useTranslation(wantedText);
    const navigate = useNavigate();
    const { pathname, search } = useLocation();
    const groupsInView = useCurrentInView();
    const itemsInView = useCurrentInView();
    const groupsFocus = useRestoredFocus('groups');
    const itemsFocus = useRestoredFocus('items');
    const group = groupOf(current);

    useEffect(() => { lastOpen[groupOf(current)] = current; }, [current]);

    const labels: Record<MarketTab, string> = {
        [MarketTab.Screener]: page.tabs.screener,
        [MarketTab.Index]: page.tabs.index,
        [MarketTab.Appraise]: appraisal.title,
        [MarketTab.Sell]: page.tabs.sell,
        [MarketTab.MyAuctions]: page.tabs.myAuctions,
        [MarketTab.ListingReview]: review.title,
        [MarketTab.TradeChat]: tradeChat.title,
        [MarketTab.Deals]: page.tabs.deals,
        [MarketTab.Wanted]: wanted.title,
        [MarketTab.Alerts]: page.tabs.alerts,
        [MarketTab.Opportunities]: opportunity.title,
        [MarketTab.Portfolio]: page.tabs.portfolio,
        [MarketTab.Sources]: page.tabs.sources,
        [MarketTab.ScanCoach]: scanCoach.tab,
        [MarketTab.HigherOrLower]: priceGame.title,
    };

    const open = (tab: MarketTab, row: Row) => {
        const to = marketLocation(tab, search);
        navigate(to, { state: to.pathname === pathname ? undefined : { marketRow: row } });
    };

    const items = tabsIn(group);
    const content = items.length === 1 ? children : (
        <div ref={itemsInView}>
            <div ref={itemsFocus}>
                <Tabs value={current} onChange={value => open(value as MarketTab, 'items')}
                    aria-label={fillTemplate(page.groupSections, { group: page.groups[group] })}
                    pt={{ list: { className: 'market-navigation__items atlas-scroll-menu' } }}
                    tabs={items.map(id => ({ id, label: labels[id], content: id === current && children }))} />
            </div>
        </div>
    );

    return (
        <div ref={groupsInView} className='market-navigation'>
            <div ref={groupsFocus}>
                <Tabs value={group} onChange={value => open(tabToOpen(value as MarketGroup, lastOpen), 'groups')} aria-label={page.sections}
                    pt={{ list: { className: 'market-navigation__groups atlas-scroll-menu' } }}
                    tabs={marketGroups.map(id => ({ id, label: page.groups[id], content: id === group && content }))} />
            </div>
        </div>
    );
};
