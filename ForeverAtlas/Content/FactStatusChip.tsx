// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Tag, type TagSeverity } from '@cratis/components/Display';
import { contentText } from './contentText';
import { ContentFactStatus } from './ContentFactStatus';
import { StateShape, useStateIcon } from '../Design/StateIcon';
import { factStatusLabels } from './labels';
import './ContentReadViews.css';

const severities: Record<ContentFactStatus, TagSeverity> = {
    [ContentFactStatus.tentative]: 'warn',
    [ContentFactStatus.confirmed]: 'success',
    [ContentFactStatus.rescheduled]: 'info',
    [ContentFactStatus.cancelled]: 'secondary',
    [ContentFactStatus.rejected]: 'danger',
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
    const filled = status === ContentFactStatus.confirmed || status === ContentFactStatus.rescheduled;
    return (
        <Tag
            className={filled ? 'content-read-tag' : 'content-read-tag content-read-tag--outline'}
            rounded
            icon={icon}
            value={factStatusLabels(labels.factStatus)[status] ?? common.unknown}
            severity={severities[status] ?? 'secondary'}
        />
    );
};

export const FixtureChip = () => {
    const { factPanel } = useTranslation(contentText);
    return (
        <span title={factPanel.fixtureTitle}>
            <Tag className='content-read-tag content-read-tag--outline' rounded severity='warn' value={factPanel.fixture} />
        </span>
    );
};
