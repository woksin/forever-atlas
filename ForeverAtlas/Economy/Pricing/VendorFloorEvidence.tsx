// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Typography } from '@mui/material';

type Evidence = { isFixture: boolean; source: string; observedAt?: Date | string | null };

export const VendorFloorEvidence = ({ quote }: { quote?: Evidence | null }) => {
    if (!quote) return null;

    return <Typography component='span' variant='caption' color='text.secondary' sx={{ display: 'block' }}>
        {quote.isFixture ? `Synthetic catalog (${quote.source})` : 'Observed item catalog'}
        {quote.observedAt ? ` · ${new Date(quote.observedAt).toLocaleString()}` : ''}
    </Typography>;
};
