// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Checkbox, FormControlLabel, Link, List, ListItem, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workshopText } from '../../workshopText';
import { Link as RouterLink } from 'react-router-dom';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { SavedPlansInWorkspace } from './Listing';
import { planProgress } from './planProgress';

export const SavedPlansPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const { saved: text } = useTranslation(workshopText);
    const format = useMessageFormat();
    const [showArchived, setShowArchived] = useState(false);
    const [result] = SavedPlansInWorkspace.use({ workspaceId });
    const plans = result.data.filter(plan => showArchived || !plan.isArchived)
        .sort((left, right) => new Date(right.snapshotAt).getTime() - new Date(left.snapshotAt).getTime() || left.name.localeCompare(right.name));
    return (
        <Panel title={text.title} aside={<FormControlLabel label={text.showArchived} control={<Checkbox checked={showArchived} onChange={event => setShowArchived(event.target.checked)} />} />}>
            <QueryState {...result} isEmpty={result.hasData && plans.length === 0} emptyMessage={text.empty}>
                <List disablePadding>
                    {plans.map(plan => (
                        <ListItem key={String(plan.id)} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                            <Link component={RouterLink} to={`/workshop/plans/${plan.id}?workspace=${workspaceId}`}>{plan.name}</Link>
                            <Typography color='text.secondary'>
                                {plan.snapshot.plan.recipeName || format.fill(text.recipeFallback, { id: plan.snapshot.inputs.recipeId })} · {format.fill(text.progress, { percent: planProgress(plan).percent })}
                                 · {format.fill(text.estimated, { minutes: planProgress(plan).minutes })}
                                {plan.snapshot.plan.blockers.length > 0 ? text.blocked : ''}
                                {plan.isArchived ? text.archived : ''}
                                {plan.isRestored ? format.fill(text.restored, { time: format.dateTime(plan.snapshotAt) }) : ''} · {plan.snapshot.catalogVersion}
                            </Typography>
                        </ListItem>
                    ))}
                </List>
            </QueryState>
        </Panel>
    );
};
