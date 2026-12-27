// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { appraisalText } from '../Appraisal/appraisalText';
import { listingReviewText } from '../Auctions/ListingReview/listingReviewText';
import { opportunitiesText } from '../Opportunities/opportunitiesText';
import { priceGameText } from '../PriceGame/priceGameText';
import { scanCoachText } from '../ScanCoach/Checklist/scanCoachText';
import { tradeChatText } from '../TradeChat/tradeChatText';
import { wantedText } from '../Watchlist/wantedText';
import { marketText } from '../marketText';
import { MarketTab } from './marketTabs';

/** The name of every Market tab, as the Market rows and the search show it. */
export const useMarketTabLabels = (): Record<MarketTab, string> => {
    const { page } = useTranslation(marketText);
    const appraisal = useTranslation(appraisalText);
    const review = useTranslation(listingReviewText);
    const opportunity = useTranslation(opportunitiesText);
    const priceGame = useTranslation(priceGameText);
    const scanCoach = useTranslation(scanCoachText);
    const tradeChat = useTranslation(tradeChatText);
    const wanted = useTranslation(wantedText);
    return {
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
};
