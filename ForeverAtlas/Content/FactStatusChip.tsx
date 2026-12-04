// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip } from '@mui/material';
import { ContentFactStatus } from './ContentFactStatus';
import { factStatusLabels } from './labels';

const colors: Record<ContentFactStatus, 'default' | 'success' | 'warning' | 'info' | 'error'> = {
    [ContentFactStatus.tentative]: 'warning',
    [ContentFactStatus.confirmed]: 'success',
    [ContentFactStatus.rescheduled]: 'info',
    [ContentFactStatus.cancelled]: 'default',
    [ContentFactStatus.rejected]: 'error',
};

/** Status of a content fact. Tentative, cancelled and rejected are outlined: they do not drive plans. */
export const FactStatusChip = ({ status }: { status: ContentFactStatus }) => (
    <Chip
        size='small'
        label={factStatusLabels[status] ?? 'Unknown'}
        color={colors[status] ?? 'default'}
        variant={status === ContentFactStatus.confirmed || status === ContentFactStatus.rescheduled ? 'filled' : 'outlined'}
    />
);

export const FixtureChip = () => <Chip size='small' variant='outlined' color='warning' label='Fixture' title='Synthetic fixture data, not real game information' />;
