// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Stack, Typography } from '@mui/material';
import { useNow } from '../../../Agenda/useNow';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { MerchantSightingsForItem, type MerchantItemOffer } from './MerchantSightings';
import { merchantSightingsText } from './merchantSightingsText';

const OfferLine = ({ offer, template, now }: { offer: MerchantItemOffer; template: string; now: Date }) => {
    const text = useTranslation(merchantSightingsText);
    const format = useMessageFormat();
    const amount = formatCopper(offer.priceCopper, format.locale);
    const bundle = offer.bundleQuantity;
    const price = bundle == null ? format.fill(text.unknownBundle, { amount })
        : bundle === 1 ? format.fill(text.unit, { amount }) : format.fill(text.bundle, { amount, count: bundle });
    const stock = offer.stock == null ? text.unknownStock : format.fill(text.limitedStock, { count: offer.stock });
    const observed = new Date(offer.observedAt);
    const instant = format.instant(observed);
    return <Typography variant='body2'>
        {format.parts(template, {
            zone: offer.zone, vendor: offer.vendor, price, stock, character: offer.observedBy,
            when: <time dateTime={observed.toISOString()} title={instant}>
                {observed > now ? instant : formatRelative(observed, now, format.locale)}
            </time>,
        })}
    </Typography>;
};

const ObservedOffers = ({ latest, floor }: { latest: MerchantItemOffer; floor?: MerchantItemOffer | null }) => {
    const text = useTranslation(merchantSightingsText);
    const now = useNow();
    return <Stack spacing={0.5} sx={{ overflowWrap: 'anywhere' }}>
        <OfferLine offer={latest} template={text.seen} now={now} />
        {floor ? <OfferLine offer={floor} template={text.floor} now={now} /> :
            <Typography variant='body2' color='text.secondary'>{text.floorUnknown}</Typography>}
        <Typography variant='caption' color='text.secondary'>{text.pastOnly}</Typography>
    </Stack>;
};

export const ItemMerchantEvidence = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [result] = MerchantSightingsForItem.use({ workspaceId, itemId });
    const evidence = result.data;
    const matches = evidence?.workspaceId?.toString() === workspaceId.toString() && evidence.itemId === itemId;
    return <QueryState {...result}>
        {matches && evidence.latest && <ObservedOffers latest={evidence.latest} floor={evidence.buyFloor} />}
    </QueryState>;
};
