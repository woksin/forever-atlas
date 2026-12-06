// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, TableCell, TableRow, Typography } from '@mui/material';
import type { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { OwnListingBuyout, OwnListingIdentity, RetainedAskEvidence } from '../AuctionEvidence';
import { useAuctionLabels } from './useAuctionLabels';
import { AuctionComparison } from './AuctionComparison';
import type { OwnAuction } from './Monitoring';
import { comparisonAt, relistUnitCopper } from './relistPrice';
import { useStateIcon } from '../../../Design/StateIcon';

const Comparison = ({ state }: { state: AuctionComparison }) => {
    const { text } = useAuctionLabels();
    const icon = useStateIcon('attention');
    const reasons: Partial<Record<AuctionComparison, string>> = {
        [AuctionComparison.unknownMarket]: text.row.noComparisonReasons.unknownMarket,
        [AuctionComparison.noAsk]: text.row.noComparisonReasons.noAsk,
        [AuctionComparison.unverifiedAsk]: text.row.noComparisonReasons.unverifiedAsk,
        [AuctionComparison.askNotRecent]: text.row.noComparisonReasons.askNotRecent,
        [AuctionComparison.noBuyout]: text.row.noComparisonReasons.noBuyout,
        [AuctionComparison.listingNotRecent]: text.row.noComparisonReasons.listingNotRecent,
    };
    if (state === AuctionComparison.undercut) return <Chip size='small' icon={icon} color='warning' label={text.row.undercut} />;
    if (state === AuctionComparison.notUndercut) return <>{text.row.notUndercut}</>;
    return (
        <>
            {text.row.noComparison}
            <Typography variant='body2' color='text.secondary'>{reasons[state]}</Typography>
        </>
    );
};

export const OwnAuctionRow = ({ row, step, names }: { row: OwnAuction; step?: number; names?: ItemNames }) => {
    const { text, format, price, dateTime, observationAge } = useAuctionLabels();
    const { listing, ask } = row;
    const now = Date.now();
    const comparison = comparisonAt(row, now);
    const suggested = relistUnitCopper(row, step, now);
    const cannotUnderbid = comparison === AuctionComparison.undercut && ask?.unitCopper === 1;
    return (
        <TableRow>
            <TableCell component='th' scope='row'><OwnListingIdentity listing={listing} itemName={ask?.itemName} names={names} /></TableCell>
            <TableCell align='right'><OwnListingBuyout listing={listing} /></TableCell>
            <TableCell><RetainedAskEvidence ask={ask} /></TableCell>
            <TableCell><Comparison state={comparison} /></TableCell>
            <TableCell align='right'>
                {suggested === undefined ? (cannotUnderbid ? text.row.floor : '—') : price(suggested)}
            </TableCell>
            <TableCell>
                {listing.expiresAt ? dateTime(listing.expiresAt) : text.row.unknown}
                <Typography variant='body2' color='text.secondary'>
                    {listing.observedAt ? format.fill(text.row.lastSeen, { age: observationAge(listing.observedAt) }) : text.row.listingTimeUnknown}
                </Typography>
            </TableCell>
        </TableRow>
    );
};
