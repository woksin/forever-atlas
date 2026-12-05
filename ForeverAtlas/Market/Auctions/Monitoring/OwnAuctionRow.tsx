// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, TableCell, TableRow, Typography } from '@mui/material';
import { isItemIdLabel, ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FixtureChip } from '../../MarketChips';
import { useAuctionLabels } from './useAuctionLabels';
import { AuctionComparison } from './AuctionComparison';
import { OwnAuction, OwnListing, RetainedAsk } from './Monitoring';
import { comparisonAt, relistUnitCopper } from './relistPrice';

const Ask = ({ ask }: { ask?: RetainedAsk | null }) => {
    const { text, format, price, observationAge } = useAuctionLabels();
    return <>
        {ask?.unitCopper == null ? text.row.noAsk : price(ask.unitCopper)}
        {ask?.isFixture && <FixtureChip />}
        {ask && (
            <Typography variant='body2' color='text.secondary'>
                {format.fill(text.row.askLine, {
                    provider: ask.providerId, factType: ask.factType || text.row.factTypeUnknown,
                    age: ask.factType === 'inferred' ? format.fill(text.row.scanUnverified, { age: observationAge(ask.observedAt) }) : observationAge(ask.observedAt),
                })}
            </Typography>
        )}
    </>;
};

const Comparison = ({ state }: { state: AuctionComparison }) => {
    const { text } = useAuctionLabels();
    const reasons: Partial<Record<AuctionComparison, string>> = {
        [AuctionComparison.unknownMarket]: text.row.noComparisonReasons.unknownMarket,
        [AuctionComparison.noAsk]: text.row.noComparisonReasons.noAsk,
        [AuctionComparison.unverifiedAsk]: text.row.noComparisonReasons.unverifiedAsk,
        [AuctionComparison.askNotRecent]: text.row.noComparisonReasons.askNotRecent,
        [AuctionComparison.noBuyout]: text.row.noComparisonReasons.noBuyout,
        [AuctionComparison.listingNotRecent]: text.row.noComparisonReasons.listingNotRecent,
    };
    if (state === AuctionComparison.undercut) return <Chip size='small' color='warning' label={text.row.undercut} />;
    if (state === AuctionComparison.notUndercut) return <>{text.row.notUndercut}</>;
    return (
        <>
            {text.row.noComparison}
            <Typography variant='body2' color='text.secondary'>{reasons[state]}</Typography>
        </>
    );
};

const ListingIdentity = ({ listing, itemName, names }: { listing: OwnListing; itemName?: string; names?: ItemNames }) => {
    const { text, format } = useAuctionLabels();
    return <>
        {listing.characterName} · <ItemLabel itemId={listing.itemId} names={!listing.isDemo && isItemIdLabel(listing.itemId, itemName) ? names : undefined} fallback={itemName || undefined} />
        <Typography variant='body2' color='text.secondary'>
            {format.fill(text.row.quantity, { quantity: listing.quantity })}{listing.auctionId && format.fill(text.row.auction, { id: listing.auctionId })}
        </Typography>
        <Typography variant='body2' color='text.secondary'>{listing.marketKey || text.row.houseUnknown}</Typography>
        {listing.isDemo && <Chip size='small' color='warning' label={text.row.demo} />}
    </>;
};

const Buyout = ({ listing }: { listing: OwnListing }) => {
    const { text, format, price } = useAuctionLabels();
    const { unitBuyoutCopper } = listing;
    const unit = unitBuyoutCopper == null ? text.row.unknown
        : Number.isInteger(unitBuyoutCopper) ? price(unitBuyoutCopper)
            : `≈ ${unitBuyoutCopper.toLocaleString(format.locale, { maximumSignificantDigits: 8 })} c`;
    return <>
        {unit}
        {listing.quantity > 1 && listing.stackBuyoutCopper != null && (
            <Typography variant='body2' color='text.secondary'>{format.fill(text.row.stack, { price: price(listing.stackBuyoutCopper) })}</Typography>
        )}
    </>;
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
            <TableCell component='th' scope='row'><ListingIdentity listing={listing} itemName={ask?.itemName} names={names} /></TableCell>
            <TableCell align='right'><Buyout listing={listing} /></TableCell>
            <TableCell><Ask ask={ask} /></TableCell>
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
