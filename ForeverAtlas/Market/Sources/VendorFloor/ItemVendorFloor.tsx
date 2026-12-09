// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Metric, Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { VendorFloorEvidence } from '../../../Economy/Pricing/VendorFloorEvidence';
import { useSourcesLabels } from '../useSourcesLabels';
import { VendorFloorForItem } from '../../../Inventory/ItemCatalog/VendorFloor/VendorFloor';

export const ItemVendorFloor = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const { text } = useSourcesLabels();
    const [result] = VendorFloorForItem.use({ workspaceId, itemId });
    const quote = result.data[0]?.quote;
    return <QueryState {...result} hasData={result.hasData}>
        {result.hasData && <>
            <Metric label={text.vendor.perUnit} value={<Money copper={quote?.unitCopper} />} hint={text.vendor.hint} />
            <VendorFloorEvidence quote={quote} />
        </>}
    </QueryState>;
};
