// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, TableCell, TableRow, Typography } from '@mui/material';
import { formatRelative } from '../../../Design/format';
import { isItemIdLabel, ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FixtureChip } from '../../MarketChips';
import { formatDateTime, formatPrice } from '../../marketFormat';
import { AuctionComparison } from './AuctionComparison';
import { OwnAuction, OwnListing, RetainedAsk } from './Monitoring';
import { comparisonAt, relistUnitCopper } from './relistPrice';

const noComparison: Partial<Record<AuctionComparison, string>> = {
    [AuctionComparison.unknownMarket]: 'Complete this character’s region, ruleset and faction mapping in Settings.',
    [AuctionComparison.noAsk]: 'No minimum ask retained for this item and house.',
    [AuctionComparison.unverifiedAsk]: 'Inferred, synthetic or otherwise unverified ask.',
    [AuctionComparison.askNotRecent]: 'Ask is over four hours old or dated in the future.',
    [AuctionComparison.noBuyout]: 'Own buyout was not observed.',
    [AuctionComparison.listingNotRecent]: 'Own listing observation is missing, over four hours old or dated in the future.',
};

const observationAge = (time: Date) => time.getTime() > Date.now()
    ? `Future timestamp (${formatDateTime(time)})`
    : `${formatRelative(time)} (${formatDateTime(time)})`;

const unitBuyout = ({ unitBuyoutCopper }: OwnListing) => {
    if (unitBuyoutCopper == null) return 'Unknown';
    if (Number.isInteger(unitBuyoutCopper)) return formatPrice(unitBuyoutCopper);
    return `≈ ${unitBuyoutCopper.toLocaleString('en-US', { maximumSignificantDigits: 8 })} c`;
};

const Ask = ({ ask }: { ask?: RetainedAsk | null }) => (
    <>
        {ask?.unitCopper == null ? 'No minimum ask' : formatPrice(ask.unitCopper)}
        {ask?.isFixture && <FixtureChip />}
        {ask && (
            <Typography variant='body2' color='text.secondary'>
                {ask.providerId} · {ask.factType || 'fact type unknown'} · {ask.factType === 'inferred' && 'Scan time unverified: '}
                {observationAge(ask.observedAt)}
            </Typography>
        )}
    </>
);

const Comparison = ({ state }: { state: AuctionComparison }) => {
    if (state === AuctionComparison.undercut) return <Chip size='small' color='warning' label='Undercut in snapshot' />;
    if (state === AuctionComparison.notUndercut) return <>Not undercut in snapshot</>;
    return (
        <>
            No comparable price
            <Typography variant='body2' color='text.secondary'>{noComparison[state]}</Typography>
        </>
    );
};

const ListingIdentity = ({ listing, itemName, names }: { listing: OwnListing; itemName?: string; names?: ItemNames }) => (
    <>
        {listing.characterName} · <ItemLabel itemId={listing.itemId} names={!listing.isDemo && isItemIdLabel(listing.itemId, itemName) ? names : undefined} fallback={itemName || undefined} />
        <Typography variant='body2' color='text.secondary'>
            Qty {listing.quantity}{listing.auctionId && ` · Auction #${listing.auctionId}`}
        </Typography>
        <Typography variant='body2' color='text.secondary'>{listing.marketKey || 'House unknown'}</Typography>
        {listing.isDemo && <Chip size='small' color='warning' label='Demo listing' />}
    </>
);

const Buyout = ({ listing }: { listing: OwnListing }) => (
    <>
        {unitBuyout(listing)}
        {listing.quantity > 1 && listing.stackBuyoutCopper != null && (
            <Typography variant='body2' color='text.secondary'>{formatPrice(listing.stackBuyoutCopper)} for the stack</Typography>
        )}
    </>
);

export const OwnAuctionRow = ({ row, step, names }: { row: OwnAuction; step?: number; names?: ItemNames }) => {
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
                {suggested === undefined ? (cannotUnderbid ? 'Cannot go below 1c' : '—') : formatPrice(suggested)}
            </TableCell>
            <TableCell>
                {listing.expiresAt ? formatDateTime(listing.expiresAt) : 'Unknown'}
                <Typography variant='body2' color='text.secondary'>
                    {listing.observedAt ? `Last seen ${observationAge(listing.observedAt)}` : 'Listing time unknown'}
                </Typography>
            </TableCell>
        </TableRow>
    );
};
