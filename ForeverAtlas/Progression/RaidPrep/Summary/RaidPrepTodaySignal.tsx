// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Link } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { useNow } from '../../../Agenda/useNow';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { raidPrepText } from '../raidPrepText';
import { useLinkedRaidPrep } from './useLinkedRaidPrep';

export const RaidPrepTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const { signal: text } = useTranslation(raidPrepText);
    const plans = useLinkedRaidPrep(workspaceId);
    const now = useNow();
    const pending = plans.filter(plan => plan.readyCount < plan.totalCount && new Date(plan.plannedAt) >= now).length;
    if (pending === 0) return null;
    return (
        <Alert severity='warning'>
            {fillTemplate(pending === 1 ? text.incompleteOne : text.incompleteMany, { count: pending })}{' '}
            <Link component={RouterLink} to={`/raid-prep?workspace=${workspaceId}`}>{text.review}</Link>
        </Alert>
    );
};
