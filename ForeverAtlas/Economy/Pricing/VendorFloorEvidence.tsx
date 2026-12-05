// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { economyText } from '../economyText';

type Evidence = { isFixture: boolean; source: string; observedAt?: Date | string | null };

export const VendorFloorEvidence = ({ quote }: { quote?: Evidence | null }) => {
    const { vendorFloor: text } = useTranslation(economyText);
    const format = useMessageFormat();
    if (!quote) return null;

    return <Typography component='span' variant='caption' color='text.secondary' sx={{ display: 'block' }}>
        {quote.isFixture ? format.fill(text.synthetic, { source: quote.source }) : text.observed}
        {quote.observedAt ? ` · ${format.dateTime(quote.observedAt)}` : ''}
    </Typography>;
};
