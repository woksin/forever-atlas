// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Metric, Money } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { VendorFloorEvidence } from '../../../Economy/Pricing/VendorFloorEvidence';
import { VendorFloorForItem } from '../../../Inventory/ItemCatalog/VendorFloor/VendorFloor';

export const ItemVendorFloor = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [result] = VendorFloorForItem.use({ workspaceId, itemId });
    const quote = result.data[0]?.quote;
    return <QueryState {...result}>
        {result.hasData && <>
            <Metric label='Vendor floor per unit' value={<Money copper={quote?.unitCopper} />} hint='NPC sell value in this workspace, not an auction quote.' />
            <VendorFloorEvidence quote={quote} />
        </>}
    </QueryState>;
};
