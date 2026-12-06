// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Typography } from '@mui/material';
import { isItemIdLabel, ItemLabel, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FixtureChip } from '../MarketChips';
import type { OwnListing, RetainedAsk } from './Monitoring/Monitoring';
import { useAuctionLabels } from './Monitoring/useAuctionLabels';
import { useStateIcon } from '../../Design/StateIcon';

export const RetainedAskEvidence = ({ ask }: { ask?: RetainedAsk | null }) => {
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

export const OwnListingIdentity = ({ listing, itemName, names }: { listing: OwnListing; itemName?: string; names?: ItemNames }) => {
    const { text, format } = useAuctionLabels();
    const demoIcon = useStateIcon('attention');
    return <>
        {listing.characterName} · <ItemLabel itemId={listing.itemId} names={!listing.isDemo && isItemIdLabel(listing.itemId, itemName) ? names : undefined} fallback={itemName || undefined} />
        <Typography variant='body2' color='text.secondary'>
            {format.fill(text.row.quantity, { quantity: listing.quantity })}{listing.auctionId && format.fill(text.row.auction, { id: listing.auctionId })}
        </Typography>
        <Typography variant='body2' color='text.secondary'>{listing.marketKey || text.row.houseUnknown}</Typography>
        {listing.isDemo && <Chip size='small' icon={demoIcon} color='warning' label={text.row.demo} />}
    </>;
};

export const OwnListingBuyout = ({ listing }: { listing: OwnListing }) => {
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
