// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Checkbox, FormControlLabel, Link, List, ListItem, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { SavedPlansInWorkspace } from './Listing';
import { planProgress } from './planProgress';

export const SavedPlansPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const [showArchived, setShowArchived] = useState(false);
    const [result] = SavedPlansInWorkspace.use({ workspaceId });
    const plans = result.data.filter(plan => showArchived || !plan.isArchived)
        .sort((left, right) => new Date(right.snapshotAt).getTime() - new Date(left.snapshotAt).getTime() || left.name.localeCompare(right.name));
    return (
        <Panel title='Saved plans' aside={<FormControlLabel label='Show archived' control={<Checkbox checked={showArchived} onChange={event => setShowArchived(event.target.checked)} />} />}>
            <QueryState {...result} isEmpty={result.hasData && plans.length === 0} emptyMessage='No saved plans to show.'>
                <List disablePadding>
                    {plans.map(plan => (
                        <ListItem key={String(plan.id)} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                            <Link component={RouterLink} to={`/workshop/plans/${plan.id}?workspace=${workspaceId}`}>{plan.name}</Link>
                            <Typography color='text.secondary'>
                                {plan.snapshot.plan.recipeName || `Recipe #${plan.snapshot.inputs.recipeId}`} · {planProgress(plan).percent}% manually checked
                                {plan.snapshot.plan.blockers.length > 0 ? ' · Blocked at snapshot' : ''}
                                {plan.isArchived ? ' · Archived' : ''} · {plan.snapshot.catalogVersion}
                            </Typography>
                        </ListItem>
                    ))}
                </List>
            </QueryState>
        </Panel>
    );
};
