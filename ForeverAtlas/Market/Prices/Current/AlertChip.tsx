// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Tag } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { useMarketFormat } from '../../useMarketFormat';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { watchlistText } from '../../Watchlist/watchlistText';
import { WatchedItem } from '../../WatchedItem';
import { useStateIcon } from '../../../Design/StateIcon';

/** Says in words when the current ask is outside a watched item's alert band. Nothing is shown without an ask. */
export const AlertChip = ({ askCopper, watched }: { askCopper?: number; watched?: WatchedItem }) => {
    const text = useTranslation(watchlistText).chip;
    const format = useMessageFormat();
    const { price } = useMarketFormat();
    const icon = useStateIcon('attention');
    if (askCopper === undefined || askCopper === null || !watched) return null;
    if (watched.alertBelowCopper != null && askCopper <= watched.alertBelowCopper) {
        return <Tag rounded icon={icon} severity='info' value={format.fill(text.atOrBelow, { price: price(watched.alertBelowCopper) })} />;
    }
    if (watched.alertAboveCopper != null && askCopper >= watched.alertAboveCopper) {
        return <Tag rounded icon={icon} severity='info' value={format.fill(text.atOrAbove, { price: price(watched.alertAboveCopper) })} />;
    }
    return null;
};
