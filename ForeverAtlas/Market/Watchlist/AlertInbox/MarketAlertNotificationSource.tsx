// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { NotificationCandidate } from '../../../Notifications/NotificationCandidate';
import { NotificationCategory } from '../../../Notifications/NotificationCategory';
import { useNewNotificationCandidates } from '../../../Notifications/useNewNotificationCandidates';
import { AllSourceHealth } from '../../Sources/Health/Health';
import { formatPrice, freshForMs } from '../../marketFormat';
import { AlertState } from '../AlertState';
import { AlertsInMarket, WatchlistAlert } from './Listing';

const isReal = (row: WatchlistAlert) => row.isFixture === false && row.factType !== 'fixture';

const toCandidate = (row: WatchlistAlert, now: number): NotificationCandidate[] => {
    if (row.state !== AlertState.triggered) return [];
    if (!isReal(row) || !row.observationKey) return [];
    const observedAt = row.observedAt?.getTime() ?? NaN;
    const age = now - observedAt;
    if (!(age >= 0 && age <= freshForMs)) return [];
    return [{
        key: row.observationKey,
        title: 'Market alert',
        body: `${row.itemName} · ${formatPrice(row.askCopper)} · ${row.marketKey}`,
        validUntil: observedAt + freshForMs,
    }];
};

const MarketInboxNotifications = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const [result] = AlertsInMarket.use({ workspaceId, marketKey });
    const now = Date.now();
    const candidates = result.isSuccess && result.isAuthorized && !result.isPerforming
        ? result.data.filter(row => row.marketKey === marketKey && row.workspaceId.toString() === workspaceId.toString())
            .flatMap(row => toCandidate(row, now))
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
