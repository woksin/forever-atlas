// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ListingCapEditor, type useListingCaps } from '../../ListingCaps';
import { PostingRuleAdvice } from '../../Selling/PostingRules/PostingRuleAdvice';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { OwnListingBuyout, OwnListingIdentity, RetainedAskEvidence } from '../AuctionEvidence';
import { useAuctionLabels } from '../Monitoring/useAuctionLabels';
import type { RelistEntry } from './RelistWorklist';
import { worklistText } from './worklistText';
import '../AuctionsViews.css';

const ReviewReason = ({ row }: { row: RelistEntry }) => {
    const text = useTranslation(worklistText);
    const { text: auctions, dateTime, observationAge, format } = useAuctionLabels();
    const { expiresAt, observedAt } = row.listing;
    return <>
        {text.reasons[row.reason as keyof typeof text.reasons]}
        {expiresAt && <span className='auctions-detail'>
            {auctions.page.headings.expiry}: {dateTime(expiresAt)}
        </span>}
        <span className='auctions-detail'>
            {observedAt ? format.fill(auctions.row.lastSeen, { age: observationAge(observedAt) }) : auctions.row.listingTimeUnknown}
        </span>
        {!row.listingIsRecent && <span className='auctions-detail'>{text.stale}</span>}
    </>;
};

const Band = ({ row }: { row: RelistEntry }) => {
    const text = useTranslation(worklistText);
    const { text: auctions, format } = useAuctionLabels();
    const band = row.priceBand ? text.bands[row.priceBand as keyof typeof text.bands] : undefined;
    const { outcomes } = row;
    const rate = outcomes?.sellThrough;
    const percent = rate == null ? undefined : new Intl.NumberFormat(format.locale, { style: 'percent', maximumFractionDigits: 1 }).format(rate);
    return <>
        {band}
        <PriceHistoryLabel depth={row.ask?.historyDepth} />
        {row.ask?.historyDepth?.isWarmingUp !== true && <span className='auctions-detail'>
            {percent == null || !outcomes ? auctions.row.unknown : format.fill(text.sample, { rate: percent, count: format.number(outcomes.sampleSize) })}
            <PriceHistoryLabel depth={outcomes?.historyDepth} />
        </span>}
    </>;
};

export const RelistWorklistRow = ({ row, names, caps }: { row: RelistEntry; names: ItemNames; caps: ReturnType<typeof useListingCaps> }) => {
    const text = useTranslation(worklistText);
    const { text: auctions, price } = useAuctionLabels();
    const { listing, ask, valueAtRiskCopper } = row;
    return <tr>
        <th scope='row'><OwnListingIdentity listing={listing} itemName={ask?.itemName} names={names} /></th>
        <td>
            <ReviewReason row={row} />
            {row.posting && <PostingRuleAdvice rule={row.posting} />}
            <ListingCapEditor itemId={listing.itemId} itemName={itemName(listing.itemId, names, ask?.itemName)} caps={caps} />
        </td>
        <td className='auctions-number'><OwnListingBuyout listing={listing} /></td>
        <td>
            <RetainedAskEvidence ask={ask} />
            {ask?.unitCopper != null && !row.askIsComparable && <span className='auctions-detail'>{text.askContext}</span>}
        </td>
        <td className='auctions-number'>
            {valueAtRiskCopper == null ? <>{auctions.row.unknown}<span className='auctions-detail'>{text.unranked}</span></> : price(valueAtRiskCopper)}
        </td>
        <td><Band row={row} /></td>
    </tr>;
};
