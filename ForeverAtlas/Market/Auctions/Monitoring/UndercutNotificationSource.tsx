// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { NotificationCandidate } from '../../../Notifications/NotificationCandidate';
import { NotificationCategory } from '../../../Notifications/NotificationCategory';
import { useNewNotificationCandidates } from '../../../Notifications/useNewNotificationCandidates';
import { freshForMs } from '../../marketFormat';
import { useMarketFormat } from '../../useMarketFormat';
import { auctionsText } from './auctionsText';
import { AuctionComparison } from './AuctionComparison';
import { AuctionsInWorkspace, OwnAuction, OwnListing, RetainedAsk } from './Monitoring';
import { comparisonAt } from './relistPrice';

// The monitor key includes a row index. Drop it for listings with an auction ID so reordering an import doesn't change their identity.
const listingIdentity = (listing: OwnListing) => listing.auctionId ? listing.key.slice(0, listing.key.lastIndexOf(':')) : listing.key;

// Match the monitor's accepted evidence, not just the presence of an ask.
const isRealAsk = (ask: RetainedAsk | undefined): ask is RetainedAsk =>
    ask?.isFixture === false && ['observed', 'community', 'official'].includes(ask.factType);

const toCandidate = (row: OwnAuction, now: number, title: string, body: (character: string, item: string, copper: number | undefined) => string): NotificationCandidate[] => {
    const { ask, listing } = row;
    if (!isRealAsk(ask) || listing.isDemo !== false) return [];
    if (!listing.observedAt || comparisonAt(row, now) !== AuctionComparison.undercut) return [];
    const expiresAt = listing.expiresAt?.getTime() ?? Infinity;
    if (expiresAt <= now) return [];
    const observedAt = ask.observedAt.getTime();
    const subjectKey = JSON.stringify([listingIdentity(listing), listing.marketKey, listing.itemId]);
    return [{
        key: JSON.stringify([subjectKey, ask.providerId, observedAt]),
        subjectKey,
        title,
        body: body(listing.characterName, ask.itemName, ask.unitCopper ?? undefined),
        characterId: listing.characterId.toString(),
        validUntil: Math.min(observedAt + freshForMs, listing.observedAt.getTime() + freshForMs, expiresAt),
    }];
};

export const UndercutNotificationSource = ({ workspaceId }: { workspaceId: Guid }) => {
    const { notification: text } = useTranslation(auctionsText);
    const { format, price } = useMarketFormat();
    const [result] = AuctionsInWorkspace.use({ workspaceId });
    const now = Date.now();
    const candidates = result.isSuccess && result.isAuthorized && !result.isPerforming
        ? result.data.flatMap(row => toCandidate(row, now, text.title,
            (character, item, copper) => format.fill(text.body, { character, item, price: price(copper) })))
        : undefined;
    useNewNotificationCandidates(NotificationCategory.Undercuts, candidates);
    return null;
};
