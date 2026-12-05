// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Link, Stack, Typography } from '@mui/material';
import { Link as RouterLink } from 'react-router-dom';
import { DemoChip } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { storageText } from '../Advising/storageText';
import { StorageSignalForWorkspace } from './TodaySignal';

export const StorageTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const { today: text } = useTranslation(storageText);
    const format = useMessageFormat();
    const [result] = StorageSignalForWorkspace.use({ workspaceId });
    const data = result.data[0];
    if (!data) return null;
    const { vendorCandidates, partialStackItems, surplusItems } = data.counts;
    const nearFull = data.nearFullBags.length > 0;
    const hasAdvice = vendorCandidates + partialStackItems + surplusItems > 0;
    if (!nearFull && !hasAdvice) return null;

    return (
        <Alert severity={nearFull ? 'warning' : 'info'}>
            <Stack direction='row' spacing={1} alignItems='center'>
                <Typography component='span' fontWeight={600}>{text.title}</Typography>
                {data.isDemo && <DemoChip />}
            </Stack>
            {nearFull && <>
                <Typography variant='body2'>{text.nearFull}</Typography>
                <Typography component='ul' variant='body2' sx={{ my: 0.5, pl: 2.5 }}>
                    {data.nearFullBags.map(bag => (
                        <li key={bag.characterId.toString()}>{format.fill(text.slots, { name: bag.name, free: bag.freeSlots, total: bag.totalSlots })}</li>
                    ))}
                </Typography>
            </>}
            <Typography variant='body2'>
                {format.fill(text.counts, { vendor: vendorCandidates, stacks: partialStackItems, surplus: surplusItems })}{' '}
                <Link component={RouterLink} to={`/inventory/storage?workspace=${workspaceId}`}>{text.open}</Link>
            </Typography>
        </Alert>
    );
};
