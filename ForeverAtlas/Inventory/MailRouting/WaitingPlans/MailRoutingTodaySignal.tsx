// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Link } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { PlansWaitingOnAlts } from './WaitingPlans';
import { formatRelative } from '../../../Design/format';

/** Optional Today hint: shown only while a saved production plan has open transfer steps whose materials are still observed on another character. */
export const MailRoutingTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = PlansWaitingOnAlts.use({ workspaceId });
    const waiting = result.data;
    if (waiting.length === 0) return null;
    const first = waiting[0];
    const holders = [...new Set(first.materials.map(material => material.fromName))];
    const receivers = [...new Set(first.materials.map(material => material.toName))];
    return (
        <Alert severity='info'>
            Plan “{first.planName}” is waiting on {first.materials.length} {first.materials.length === 1 ? 'material' : 'materials'} held
            by {holders.join(', ')} for {receivers.join(', ')}, as planned {formatRelative(first.snapshotAt)}.
            {waiting.length > 1 && ` ${waiting.length - 1} more saved ${waiting.length === 2 ? 'plan is' : 'plans are'} waiting the same way.`}{' '}
            <Link component={RouterLink} to={`/workshop/plans/${first.planId}?workspace=${workspaceId}`}>Open the plan</Link>
            {' · '}
            <Link component={RouterLink} to={`/inventory?workspace=${workspaceId}`}>Inventory</Link>
        </Alert>
    );
};
