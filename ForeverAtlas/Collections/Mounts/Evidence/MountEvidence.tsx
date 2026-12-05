// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { MountJournalsInWorkspace } from './Evidence';

export const MountEvidence = ({ workspaceId }: { workspaceId: Guid }) => {
    const [result] = MountJournalsInWorkspace.use({ workspaceId });
    return <section aria-labelledby='mount-evidence'>
        <Typography component='h2' variant='h2' id='mount-evidence'>Observed mount journals</Typography>
        <Typography>Each list shows what one character’s journal reported as collected. Ownership scope is unknown; an ID absent from a list is not evidence of a missing mount.</Typography>
        <QueryState {...result} isEmpty={!result.data.length} emptyMessage='No positive mount observations imported for this workspace.'>
            {result.data.map(journal => <details key={journal.characterId.toString()}>
                <summary>{journal.isDemo && 'Synthetic fixture · '}{journal.name} · account alias {journal.accountAlias ?? 'unknown'} · {journal.journalIds.length} observed</summary>
                <Typography>Observer key: {journal.sourceCharacterKey ?? 'unknown'} · Partial observation: {journal.observedAt ? new Date(journal.observedAt).toLocaleString() : 'time unknown'}</Typography>
                <Typography>Mount journal IDs: {journal.journalIds.join(', ')}</Typography>
            </details>)}
        </QueryState>
    </section>;
};
