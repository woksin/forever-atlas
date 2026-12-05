// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Link } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { useNow } from '../../../Agenda/useNow';
import { useLinkedRaidPrep } from './useLinkedRaidPrep';

export const RaidPrepTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const plans = useLinkedRaidPrep(workspaceId);
    const now = useNow();
    const pending = plans.filter(plan => plan.readyCount < plan.totalCount && new Date(plan.plannedAt) >= now).length;
    if (pending === 0) return null;
    return (
        <Alert severity='warning'>
            Raid prep incomplete for {pending} upcoming {pending === 1 ? 'raid plan' : 'raid plans'}.{' '}
            <Link component={RouterLink} to={`/raid-prep?workspace=${workspaceId}`}>Review raid prep</Link>
        </Alert>
    );
};
