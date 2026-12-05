// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { collectionKindLabels } from '../../../Collections/Goals/collectionKindLabels';
import { OpportunitiesInWorkspace } from './Planning';

export const OpportunityPlan = ({ workspaceId }: { workspaceId: Guid }) => {
    const [budgetMinutes, setBudget] = useState(90);
    const [result] = OpportunitiesInWorkspace.use({ workspaceId, budgetMinutes });
    return <section aria-labelledby='session-plan'>
        <Typography component='h2' variant='h2' id='session-plan'>Opportunity plan</Typography>
        <label>Session budget <select value={budgetMinutes} onChange={event => setBudget(Number(event.target.value))}>
            {[15, 30, 60, 90, 120, 240, 480].map(minutes => <option key={minutes} value={minutes}>{minutes} minutes</option>)}
        </select></label>
        <Typography variant='body2'>Fits the most pending goals into your session. Blocks use your own time and run estimates; they do not predict drops or completion.</Typography>
        <QueryState {...result} isEmpty={!result.data.length} emptyMessage='No pending block fits this budget.'>
            <ol>{result.data.map(block => <li key={`${block.claims[0].kind}:${block.claims[0].collectibleId}`}>
                {block.sharedRun == null ? 'Solo block' : `Shared run ${block.sharedRun}`} · {block.minutes} min: {block.claims.map(claim => `${collectionKindLabels[claim.kind]} #${claim.collectibleId}`).join(', ')}
            </li>)}</ol>
        </QueryState>
    </section>;
};
