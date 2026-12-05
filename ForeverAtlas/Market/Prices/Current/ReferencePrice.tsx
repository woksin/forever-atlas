// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { usePricesLabels } from '../usePricesLabels';
import type { ItemPrice } from './Current';

export const ReferencePrice = ({ price }: { price: Pick<ItemPrice, 'referenceCopper' | 'referenceHistoryDepth'> }) => {
    const { price: formatPrice } = usePricesLabels();
    return <>
        {price.referenceCopper != null && formatPrice(price.referenceCopper)}
        <PriceHistoryLabel depth={price.referenceHistoryDepth} />
    </>;
};
