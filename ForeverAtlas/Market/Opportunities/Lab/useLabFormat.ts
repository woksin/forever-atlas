// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useMarketFormat } from '../../useMarketFormat';
import { UnitAskView } from './Lab';
import { labText } from './labText';

/** Display only; non-integral unit prices stay exact rational values from the server. */
export const useLabFormat = () => {
    const text = useTranslation(labText);
    const market = useMarketFormat();
    const copper = (value?: string | null) => {
        if (value == null) return market.price(undefined);
        const safe = Number(value);
        return Number.isSafeInteger(safe) ? market.price(safe) : `${value}c`;
    };
    const ask = (price: UnitAskView) => price.wholeUnitCopper != null ? copper(price.wholeUnitCopper) :
        market.format.fill(text.rational, { total: copper(price.totalCopper), units: market.quantity(price.units) });
    return { ...market, text, copper, ask };
};
