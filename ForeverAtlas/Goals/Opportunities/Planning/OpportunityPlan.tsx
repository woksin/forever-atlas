// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useCollectionKindLabels } from '../../../Collections/Goals/collectionKindLabels';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { goalsText } from '../../goalsText';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';

import { OpportunitiesInWorkspace } from './Planning';
import '../../Goals.css';

export const OpportunityPlan = ({ workspaceId }: { workspaceId: Guid }) => {
    const { plan: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const collectionKindLabels = useCollectionKindLabels();
    const [budgetMinutes, setBudget] = useState(90);
    const [result] = OpportunitiesInWorkspace.use({ workspaceId, budgetMinutes });
    return <section aria-labelledby='session-plan' className='goals-column'>
        <h2 id='session-plan' className='goals-h2'>{text.title}</h2>
        <LabeledDropdown label={text.budget} width='12rem' className='goals-start' value={budgetMinutes} onChange={setBudget}
            options={[15, 30, 60, 90, 120, 240, 480].map(minutes => ({ value: minutes, label: format.fill(text.minutes, { minutes }) }))} />
        <p className='goals-body2'>{text.intro}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={!result.data.length} emptyMessage={text.empty}>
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
