// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Money, Metric } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { VendorFloorEvidence } from '../../../Economy/Pricing/VendorFloorEvidence';
import { VendorFloorForPlannedOutput } from './ValuingOutput';

export const OutputVendorFloor = ({ workspaceId, itemId, quantity }: { workspaceId: Guid; itemId: number; quantity: number }) => {
    const [result] = VendorFloorForPlannedOutput.use({ workspaceId, itemId, quantity });
    return <QueryState {...result}>
        {result.hasData && <Box>
            <Metric label='Current vendor floor for planned output' value={<Money copper={result.data?.totalCopper} />} hint='Estimated NPC sale proceeds for the planned quantity; not part of saved costs or realized cash.' />
            <VendorFloorEvidence quote={result.data?.quote} />
        </Box>}
    </QueryState>;
};
