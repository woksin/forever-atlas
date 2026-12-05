// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Money, Metric } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { VendorFloorEvidence } from '../../../Economy/Pricing/VendorFloorEvidence';
import { VendorFloorForPlannedOutput } from './ValuingOutput';
import { workshopText } from '../../workshopText';

export const OutputVendorFloor = ({ workspaceId, itemId, quantity }: { workspaceId: Guid; itemId: number; quantity: number }) => {
    const { output: text } = useTranslation(workshopText);
    const [result] = VendorFloorForPlannedOutput.use({ workspaceId, itemId, quantity });
    return <QueryState {...result}>
        {result.hasData && <Box>
            <Metric label={text.label} value={<Money copper={result.data?.totalCopper} />} hint={text.hint} />
            <VendorFloorEvidence quote={result.data?.quote} />
        </Box>}
    </QueryState>;
};
