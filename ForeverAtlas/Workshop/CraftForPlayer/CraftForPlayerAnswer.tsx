// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { coins } from '../../Design/coins';
import { HeadlineCard } from '../../Design/HeadlineCard';
import { CopyMessage } from '../../Groups/CopyMessage/CopyMessage';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { CraftQuote } from './CraftQuote';
import { maxCopper } from './calculateCraftQuote';
import { craftForPlayerText } from './craftForPlayerText';

export const CraftForPlayerAnswer = ({ quote, item }: { quote: CraftQuote; item: string }) => {
    const text = useTranslation(craftForPlayerText);
    const locale = useLocale()?.formatLocale;
    const money = (copper: bigint) => coins(copper, locale);
    const { askingCopper, materialsCopper, timeCopper, extraCopper, offer } = quote;
    const price = money(askingCopper);
    const parts = [
        materialsCopper > 0n && fillTemplate(text.materialsPart, { price: money(materialsCopper) }),
        timeCopper > 0n && fillTemplate(text.timePart, { price: money(timeCopper) }),
        extraCopper > 0n && fillTemplate(text.extraPart, { price: money(extraCopper) }),
    ].filter(Boolean).join(' · ');
    const hourly = offer?.hourlyCopper;

    return <>
        {askingCopper > 0n && <HeadlineCard ariaLabel={text.asking} label={text.asking} value={price} basis={parts} />}
        {materialsCopper > 0n && <p className='agenda-text'>{fillTemplate(text.minimum, { price: money(materialsCopper) })}</p>}
        {offer && <div className='agenda-stack agenda-stack--tight'>
            <p className='agenda-text'>{offer.remainingCopper < 0n
                ? fillTemplate(text.loss, { price: money(-offer.remainingCopper) })
                : fillTemplate(text.remaining, { price: money(offer.remainingCopper) })}</p>
            {offer.belowAsking && <p className='agenda-text'>{text.below}</p>}
            {hourly !== undefined && <p className='agenda-text'>{hourly < -maxCopper || hourly > maxCopper
                ? text.rateTooLarge
                : fillTemplate(text.perHour, { price: money(hourly) })}</p>}
        </div>}
        {askingCopper > 0n && <CopyMessage title={text.message} message={fillTemplate(item ? text.withItem : text.withoutItem, { item, price })} copyLabel={text.copy} />}
    </>;
};
