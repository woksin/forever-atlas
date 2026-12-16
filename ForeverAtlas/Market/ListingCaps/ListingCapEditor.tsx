// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { NumberInput } from '@cratis/components/Common';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { listingCapText } from './listingCapText';
import type { useListingCaps } from './useListingCaps';

interface ListingCapEditorProps {
    itemId: number;
    itemName: string;
    caps: ReturnType<typeof useListingCaps>;
}

export const ListingCapEditor = ({ itemId, itemName, caps }: ListingCapEditorProps) => {
    const id = useId();
    const text = useTranslation(listingCapText);
    const format = useMessageFormat();
    const review = caps.review(itemId);

    return <div>
        <label htmlFor={id}>{format.fill(text.label, { item: itemName })}</label>
        <NumberInput id={id} formatLocale={format.locale} value={review?.cap ?? null} min={0} max={Number.MAX_SAFE_INTEGER}
            maximumFractionDigits={0} showSteppers={false} placeholder={text.unset} onChange={value => caps.change(itemId, value)} />
        <div aria-live='polite'>
            {review && <>
                <div>{review.live === undefined ? (caps.counting ? text.counting : text.unavailable) : format.fill(text.count, {
                    live: format.number(review.live), cap: format.number(review.cap),
                })}</div>
                {review.holdBack && <strong>{text.holdBack}</strong>}
            </>}
            {caps.saveFailed && <div>{text.notSaved}</div>}
        </div>
    </div>;
};
