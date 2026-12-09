// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { useNow } from '../../../Agenda/useNow';
import { formatCopper, formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { MerchantSightingsForItem, type MerchantItemOffer } from './MerchantSightings';
import { merchantSightingsText } from './merchantSightingsText';
import '../../inventory.css';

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
    return <p className='inventory-body'>
        {format.parts(template, {
            zone: offer.zone, vendor: offer.vendor, price, stock, character: offer.observedBy,
            when: <time dateTime={observed.toISOString()} title={instant}>
                {observed > now ? instant : formatRelative(observed, now, format.locale)}
            </time>,
        })}
    </p>;
};

const ObservedOffers = ({ latest, floor }: { latest: MerchantItemOffer; floor?: MerchantItemOffer | null }) => {
    const text = useTranslation(merchantSightingsText);
    const now = useNow();
    return <div className='inventory-stack inventory-stack--tight inventory-stack--wrap'>
        <OfferLine offer={latest} template={text.seen} now={now} />
        {floor ? <OfferLine offer={floor} template={text.floor} now={now} /> :
            <p className='inventory-body inventory-secondary'>{text.floorUnknown}</p>}
        <span className='inventory-caption'>{text.pastOnly}</span>
    </div>;
};

export const ItemMerchantEvidence = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [result] = MerchantSightingsForItem.use({ workspaceId, itemId });
    const evidence = result.isReady && result.hasData ? result.data : undefined;
    const matches = evidence?.workspaceId?.toString() === workspaceId.toString() && evidence.itemId === itemId;
    return <QueryState {...result} hasData={result.hasData}>
        {matches && evidence.latest && <ObservedOffers latest={evidence.latest} floor={evidence.buyFloor} />}
    </QueryState>;
};
