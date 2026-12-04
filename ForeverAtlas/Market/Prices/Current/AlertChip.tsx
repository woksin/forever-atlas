// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip } from '@mui/material';
import { WatchedItem } from '../../WatchedItem';
import { formatPrice } from '../../marketFormat';

/** Says in words when the current ask is outside a watched item's alert band. Nothing is shown without an ask. */
export const AlertChip = ({ askCopper, watched }: { askCopper?: number; watched?: WatchedItem }) => {
    if (askCopper === undefined || askCopper === null || !watched) return null;
    if (watched.alertBelowCopper != null && askCopper <= watched.alertBelowCopper) {
        return <Chip size='small' color='info' label={`At or below ${formatPrice(watched.alertBelowCopper)}`} />;
    }
    if (watched.alertAboveCopper != null && askCopper >= watched.alertAboveCopper) {
        return <Chip size='small' color='info' label={`At or above ${formatPrice(watched.alertAboveCopper)}`} />;
    }
    return null;
};
