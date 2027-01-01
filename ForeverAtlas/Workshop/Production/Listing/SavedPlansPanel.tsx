// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { AtlasLink } from '../../../Design/AtlasLink';
import { useBreakpointDown } from '../../../Design/useMediaQuery';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { SavedPlansInWorkspace } from './Listing';
import { planProgress } from './planProgress';
import '../../workshop.css';

export const SavedPlansPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const { saved: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const [showsAll, setShowsAll] = useState(false);
    const phone = useBreakpointDown('sm');
    const preview = 3;
    const [showArchived, setShowArchived] = useState(false);
    const [result] = SavedPlansInWorkspace.use({ workspaceId });
    const plans = result.data.filter(plan => showArchived || !plan.isArchived)
        .sort((left, right) => new Date(right.snapshotAt).getTime() - new Date(left.snapshotAt).getTime() || left.name.localeCompare(right.name));
    return (
        <Panel title={text.title} aside={<Checkbox label={text.showArchived} checked={showArchived} onChange={setShowArchived} />}>
            <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && plans.length === 0} emptyMessage={text.empty}>
                <ul className='workshop-list'>
                    {(!phone || showsAll ? plans : plans.slice(0, preview)).map(plan => (
                        <li key={String(plan.id)} className='workshop-list__item workshop-list__item--inline'>
                            <AtlasLink to={`/workshop/plans/${plan.id}?workspace=${workspaceId}`}>{plan.name}</AtlasLink>
                            <p className='workshop-text workshop-text--secondary'>
                                {plan.snapshot.plan.recipeName || format.fill(text.recipeFallback, { id: plan.snapshot.inputs.recipeId })} · {format.fill(text.progress, { percent: planProgress(plan).percent })}
                                 · {format.fill(text.estimated, { minutes: planProgress(plan).minutes })}
                                {plan.snapshot.plan.blockers.length > 0 ? text.blocked : ''}
                                {plan.isArchived ? text.archived : ''}
                                {plan.isRestored ? format.fill(text.restored, { time: format.dateTime(plan.snapshotAt) }) : ''} · {plan.snapshot.catalogVersion}
                            </p>
                        </li>
                    ))}
                </ul>
                {phone && plans.length > preview && <div>
                    <Button variant='outline' aria-expanded={showsAll} onClick={() => setShowsAll(!showsAll)}
                        label={format.fill(showsAll ? text.showFewer : text.showAll, { count: format.number(showsAll ? preview : plans.length) })} />
                </div>}
            </QueryState>
        </Panel>
    );
};
