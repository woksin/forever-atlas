// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ObservedLockoutsInWorkspace } from '../../Agenda/Lockouts/Observing/Observing';
import { formatInstant } from '../../Farming/money';
import { freshnessOf } from './freshness';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Saved instances the last import observed for this character. Whether a reset has passed is decided by the Agenda, not here. */
export const LockoutsSection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = ObservedLockoutsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const mine = result.data.find(lockouts => lockouts.id.toString() === characterId);
    const rows = [...(mine?.instances ?? [])].sort((a, b) => Number(b.locked) - Number(a.locked)).slice(0, top);
    return (
        <HubSection
            title='Lockouts'
            isLoading={!result.hasData && result.isPerforming}
            freshness={freshnessOf(mine?.observedAt, mine?.completeness)}
            observedAt={mine?.observedAt}
            howToImport='No saved instances were imported. Log in with the addon enabled and export again.'
            link={{ to: `/agenda?character=${characterId}`, label: 'Open Agenda' }}>
            {rows.length === 0
                ? <Typography variant='body2'>No saved instances at the last import.</Typography>
                : (
                    <HubRows label='Observed lockouts'>
                        {rows.map(row => (
                            <li key={`${row.name}:${row.difficultyId ?? ''}`}>
                                {row.name}{row.difficulty ? ` (${row.difficulty})` : ''} — {row.locked ? 'saved' : 'not saved'}{row.resetsAt ? `, resets ${formatInstant(row.resetsAt)}` : ''}
                            </li>
                        ))}
                    </HubRows>
                )}
            {(mine?.instances.length ?? 0) > top && <Typography variant='caption' color='text.secondary'>Showing {top} of {mine?.instances.length}.</Typography>}
        </HubSection>
    );
};
