// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Alert, Link } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { GoalTreeInWorkspace } from './Overview/Overview';
import { goalTreeText } from './goalTreeText';
import { EntityCardTrigger } from '../../Layout/Cards/EntityCard';

/**
 * Optional Today hint: shown only while the goal tree has an open goal with no open sub-goal. It names the first
 * one that is not waiting on another goal and never ranks or scores goals.
 */
export const GoalTreeTodaySignal = ({ workspaceId }: { workspaceId: Guid }) => {
    const { today: text } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const [result] = GoalTreeInWorkspace.use({ workspaceId });
    const overview = result.data?.[0];
    if (!overview || overview.openLeafGoals === 0) return null;
    const first = overview.goals.find(goal => goal.isOpenLeaf && goal.nextSteps.length > 0);
    return (
        <Alert severity={overview.overdueGoals > 0 ? 'warning' : 'info'}>
            {format.fill(overview.openLeafGoals === 1 ? text.signalOne : text.signalMany, { count: overview.openLeafGoals })}
            {overview.overdueGoals > 0 && format.fill(overview.overdueGoals === 1 ? text.overdueOne : text.overdueMany, { count: overview.overdueGoals })}
            {first && format.fill(text.first, { name: first.name })}{first && <EntityCardTrigger entity={{ kind: 'goal', id: first.goalId.toString() }} name={first.name} />}{' '}
            <Link component={RouterLink} to={`/goals?workspace=${workspaceId}`}>{text.open}</Link>
        </Alert>
    );
};
