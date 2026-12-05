// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useCollectionKindLabels } from '../../../Collections/Goals/collectionKindLabels';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { goalsText } from '../../goalsText';

import { OpportunitiesInWorkspace } from './Planning';

export const OpportunityPlan = ({ workspaceId }: { workspaceId: Guid }) => {
    const { plan: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const collectionKindLabels = useCollectionKindLabels();
    const [budgetMinutes, setBudget] = useState(90);
    const [result] = OpportunitiesInWorkspace.use({ workspaceId, budgetMinutes });
    return <section aria-labelledby='session-plan'>
        <Typography component='h2' variant='h2' id='session-plan'>{text.title}</Typography>
        <label>{text.budget} <select value={budgetMinutes} onChange={event => setBudget(Number(event.target.value))}>
            {[15, 30, 60, 90, 120, 240, 480].map(minutes => <option key={minutes} value={minutes}>{format.fill(text.minutes, { minutes })}</option>)}
        </select></label>
        <Typography variant='body2'>{text.intro}</Typography>
        <QueryState {...result} isEmpty={!result.data.length} emptyMessage={text.empty}>
            <ol>{result.data.map(block => <li key={`${block.claims[0].kind}:${block.claims[0].collectibleId}`}>
                {format.fill(text.block, {
                    kind: block.sharedRun == null ? text.solo : format.fill(text.shared, { run: block.sharedRun }),
                    minutes: block.minutes,
                    claims: block.claims.map(claim => format.fill(text.claim, { kind: collectionKindLabels[claim.kind], id: claim.collectibleId })).join(', '),
                })}
            </li>)}</ol>
        </QueryState>
    </section>;
};
