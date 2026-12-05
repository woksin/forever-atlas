// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { NotificationCandidate } from '../../../Notifications/NotificationCandidate';
import { NotificationCategory } from '../../../Notifications/NotificationCategory';
import { useNewNotificationCandidates } from '../../../Notifications/useNewNotificationCandidates';
import { AllSourceHealth } from '../../Sources/Health/Health';
import { freshForMs } from '../../marketFormat';
import { useMarketFormat } from '../../useMarketFormat';
import { watchlistText } from '../watchlistText';
import { AlertState } from '../AlertState';
import { AlertsInMarket, WatchlistAlert } from './Listing';

const isReal = (row: WatchlistAlert) => row.isFixture === false && row.factType !== 'fixture';

const toCandidate = (row: WatchlistAlert, now: number, title: string, body: string): NotificationCandidate[] => {
    if (row.state !== AlertState.triggered) return [];
    if (!isReal(row) || !row.observationKey) return [];
    const observedAt = row.observedAt?.getTime() ?? NaN;
    const age = now - observedAt;
    if (!(age >= 0 && age <= freshForMs)) return [];
    return [{
        key: row.observationKey,
        title,
        body,
        validUntil: observedAt + freshForMs,
    }];
};

const MarketInboxNotifications = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const text = useTranslation(watchlistText).notification;
    const { format, price } = useMarketFormat();
    const [result] = AlertsInMarket.use({ workspaceId, marketKey });
    const now = Date.now();
    const candidates = result.isSuccess && result.isAuthorized && !result.isPerforming
        ? result.data.filter(row => row.marketKey === marketKey && row.workspaceId.toString() === workspaceId.toString())
            .flatMap(row => toCandidate(row, now, text.title, format.fill(text.body, { item: row.itemName, price: price(row.askCopper), market: row.marketKey })))
        : undefined;
    useNewNotificationCandidates(NotificationCategory.MarketAlerts, candidates);
    return null;
};

/** Watch the same inbox read model for every real market, independently of the market page's selector. */
export const MarketAlertNotificationSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = AllSourceHealth.use();
    const markets = new Set(result.isSuccess && result.isAuthorized
        ? result.data.flatMap(source => source.isFixture === false && source.marketKey && source.lastSuccessAt ? [source.marketKey] : [])
        : []);
    return <>{[...markets].map(marketKey => <MarketInboxNotifications key={marketKey} workspaceId={workspaceId} marketKey={marketKey} />)}</>;
};
