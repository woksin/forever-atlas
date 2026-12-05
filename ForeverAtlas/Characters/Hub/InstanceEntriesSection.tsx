// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { HourlyCapInWorkspace } from '../../Agenda/Instances';
import { formatInstant } from '../../Farming/money';
import { HubProps, HubRows, HubSection } from './HubSection';

const top = 5;

/** Instance entries the player logged by hand in the last hour. The game does not report entries, so this is never imported. */
export const InstanceEntriesSection = ({ characterId, workspaceId }: HubProps) => {
    const [result] = HourlyCapInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const cap = result.data[0];
    const mine = (cap?.entriesInWindow ?? []).filter(entry => entry.characterId.toString() === characterId);
    return (
        <HubSection
            title='Instance entries'
            isLoading={!result.hasData && result.isPerforming}
            freshness={mine.length > 0 ? 'fresh' : 'none'}
            observedAt={mine[0]?.enteredAt}
            howToImport='No instance entries logged for this character in the last hour. Entries are logged by hand on the Agenda; the game does not report them.'
            link={{ to: `/agenda?character=${characterId}`, label: 'Open Agenda' }}>
            {cap && <Typography variant='body2'>{cap.entriesInLastHour} of {cap.capPerHour} account entries in the last hour{cap.isDefaultCap ? ' (default cap, unverified)' : ''}; {mine.length} by this character.</Typography>}
            <HubRows label='Recent instance entries'>
                {mine.slice(0, top).map(entry => <li key={`${entry.instance}:${entry.enteredAt.toString()}`}>{entry.instance} — {formatInstant(entry.enteredAt)}</li>)}
            </HubRows>
        </HubSection>
    );
};
