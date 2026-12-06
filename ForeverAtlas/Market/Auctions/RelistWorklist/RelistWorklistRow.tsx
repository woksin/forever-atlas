// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PostingRuleAdvice } from '../../Selling/PostingRules/PostingRuleAdvice';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { TableCell, TableRow, Typography } from '@mui/material';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { OwnListingBuyout, OwnListingIdentity, RetainedAskEvidence } from '../AuctionEvidence';
import { useAuctionLabels } from '../Monitoring/useAuctionLabels';
import type { RelistEntry } from './RelistWorklist';
import { worklistText } from './worklistText';

const ReviewReason = ({ row }: { row: RelistEntry }) => {
    const text = useTranslation(worklistText);
    const { text: auctions, dateTime, observationAge, format } = useAuctionLabels();
    const { expiresAt, observedAt } = row.listing;
    return <>
        {text.reasons[row.reason as keyof typeof text.reasons]}
        {expiresAt && <Typography variant='body2' color='text.secondary'>
            {auctions.page.headings.expiry}: {dateTime(expiresAt)}
        </Typography>}
        <Typography variant='body2' color='text.secondary'>
            {observedAt ? format.fill(auctions.row.lastSeen, { age: observationAge(observedAt) }) : auctions.row.listingTimeUnknown}
        </Typography>
        {!row.listingIsRecent && <Typography variant='body2' color='text.secondary'>{text.stale}</Typography>}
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
        {row.ask?.historyDepth?.isWarmingUp !== true && <Typography variant='body2' color='text.secondary'>
            {percent == null || !outcomes ? auctions.row.unknown : format.fill(text.sample, { rate: percent, count: format.number(outcomes.sampleSize) })}
            <PriceHistoryLabel depth={outcomes?.historyDepth} />
        </Typography>}
    </>;
};

export const RelistWorklistRow = ({ row, names }: { row: RelistEntry; names: ItemNames }) => {
    const text = useTranslation(worklistText);
    const { text: auctions, price } = useAuctionLabels();
    const { listing, ask, valueAtRiskCopper } = row;
    return <TableRow>
        <TableCell component='th' scope='row'><OwnListingIdentity listing={listing} itemName={ask?.itemName} names={names} /></TableCell>
        <TableCell><ReviewReason row={row} />{row.posting && <PostingRuleAdvice rule={row.posting} />}</TableCell>
        <TableCell align='right'><OwnListingBuyout listing={listing} /></TableCell>
        <TableCell>
            <RetainedAskEvidence ask={ask} />
            {ask?.unitCopper != null && !row.askIsComparable && <Typography variant='body2' color='text.secondary'>{text.askContext}</Typography>}
        </TableCell>
        <TableCell align='right'>
            {valueAtRiskCopper == null ? <>{auctions.row.unknown}<Typography variant='body2' color='text.secondary'>{text.unranked}</Typography></> : price(valueAtRiskCopper)}
        </TableCell>
        <TableCell><Band row={row} /></TableCell>
    </TableRow>;
};
