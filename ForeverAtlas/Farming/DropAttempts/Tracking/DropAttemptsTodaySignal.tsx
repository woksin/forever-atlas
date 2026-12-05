// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Link } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { DropAttemptsInWorkspace } from './Tracking';
import { formatChance } from './dropAttemptText';

/** Optional Today hint: shown only while the player has open drop targets. It suggests nothing Atlas cannot observe. */
export const DropAttemptsTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = DropAttemptsInWorkspace.use({ workspaceId });
    const open = (result.data[0]?.targets ?? []).filter(target => !target.obtained);
    if (open.length === 0) return null;
    const longest = open.reduce((most, target) => target.attempts > most.attempts ? target : most);
    return (
        <Alert severity='info'>
            Hunting {open.length} {open.length === 1 ? 'drop' : 'drops'}. {longest.name}: {longest.attempts.toLocaleString()} {longest.attempts === 1 ? 'attempt' : 'attempts'} so far
            {longest.chanceSeenByNow != null && ` (${formatChance(longest.chanceSeenByNow)} chance of having seen it by now, based on your estimate)`}.{' '}
            <Link component={RouterLink} to={`/farming/drop-attempts?workspace=${workspaceId}`}>Open drop attempts</Link>
        </Alert>
    );
};
