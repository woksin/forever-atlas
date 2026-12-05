// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { contentText } from './contentText';
import { ContentFactStatus } from './ContentFactStatus';
import { StateShape, useStateIcon } from '../Design/StateIcon';
import { factStatusLabels } from './labels';

const colors: Record<ContentFactStatus, 'default' | 'success' | 'warning' | 'info' | 'error'> = {
    [ContentFactStatus.tentative]: 'warning',
    [ContentFactStatus.confirmed]: 'success',
    [ContentFactStatus.rescheduled]: 'info',
    [ContentFactStatus.cancelled]: 'default',
    [ContentFactStatus.rejected]: 'error',
};

const shapes: Record<ContentFactStatus, StateShape> = {
    [ContentFactStatus.tentative]: 'partial',
    [ContentFactStatus.confirmed]: 'good',
    [ContentFactStatus.rescheduled]: 'attention',
    [ContentFactStatus.cancelled]: 'neutral',
    [ContentFactStatus.rejected]: 'bad',
};

/** Status of a content fact. Tentative, cancelled and rejected are outlined: they do not drive plans. */
export const FactStatusChip = ({ status }: { status: ContentFactStatus }) => {
    const { common, labels } = useTranslation(contentText);
    const icon = useStateIcon(shapes[status] ?? 'neutral');
    return (
    <Chip
        size='small'
        icon={icon}
        label={factStatusLabels(labels.factStatus)[status] ?? common.unknown}
        color={colors[status] ?? 'default'}
        variant={status === ContentFactStatus.confirmed || status === ContentFactStatus.rescheduled ? 'filled' : 'outlined'}
    />
    );
};

export const FixtureChip = () => {
    const { factPanel } = useTranslation(contentText);
    return <Chip size='small' variant='outlined' color='warning' label={factPanel.fixture} title={factPanel.fixtureTitle} />;
};
