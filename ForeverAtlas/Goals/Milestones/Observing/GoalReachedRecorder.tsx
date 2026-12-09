// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useMemo, useRef } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { QueryResultWithState } from '@cratis/arc/queries';
import type { Guid } from '@cratis/fundamentals';
import { GoldGoalStatus } from '../../Gold/GoldGoalStatus';
import { GoldGoalsInWorkspace } from '../../Gold/Progress/Progress';
import { goalKey, goldGoalProgress, treeGoalProgress, workspaceGoalOverview } from '../../goalProgress';
import { useReachedGoalNotifications } from '../../Notifications/useReachedGoalNotifications';
import { GoalTreeInWorkspace } from '../../Tree/Overview/Overview';
import { GoalKind } from '../GoalKind';
import { type GoalMilestone, GoalMilestonesInWorkspace } from '../Listing/Listing';
import { GoalReachedRecorderViewModel } from './GoalReachedRecorderViewModel';
import { RecordGoalsReached } from './Observing';

const observedKeys = (milestones: QueryResultWithState<GoalMilestone[]>): ReadonlySet<string> | undefined =>
    milestones.isSuccess && milestones.isReady && milestones.isAuthorized
        ? new Set(milestones.data.filter(milestone => milestone.reachedObservedAt != null).map(milestone => goalKey(milestone.kind, milestone.goalId)))
        : undefined;

const pendingIds = (kind: GoalKind, goals: { goalId: Guid }[], observed: ReadonlySet<string> | undefined, sent: ReadonlySet<string>): Guid[] =>
    observed ? goals.map(goal => goal.goalId).filter(id => !observed.has(goalKey(kind, id)) && !sent.has(goalKey(kind, id))) : [];

/** Records first-seen milestones for the selected non-demo workspace, independent of browser alert opt-in. */
export const GoalReachedRecorder = withViewModel<GoalReachedRecorderViewModel, { workspaceId: Guid }>(GoalReachedRecorderViewModel, ({ viewModel, props: { workspaceId } }) => {
    const [tree] = GoalTreeInWorkspace.use({ workspaceId });
    const [gold] = GoldGoalsInWorkspace.use({ workspaceId });
    const [milestones] = GoalMilestonesInWorkspace.use({ workspaceId });
    const [command] = RecordGoalsReached.use();
    const sent = useRef(new Set<string>());

    const treeOverview = workspaceGoalOverview(tree, workspaceId);
    const goldOverview = workspaceGoalOverview(gold, workspaceId);
    const observed = observedKeys(milestones);
    const reachedAccount = useMemo(() => treeOverview && !treeOverview.containsDemoData
        ? treeOverview.goals.filter(goal => goal.reachedByObservation) : [], [treeOverview]);
    const reachedGold = useMemo(() => goldOverview && !goldOverview.containsDemoData
        ? goldOverview.goals.filter(goal => goal.status === GoldGoalStatus.reached) : [], [goldOverview]);
    useReachedGoalNotifications(observed, [...reachedAccount.map(treeGoalProgress), ...reachedGold.map(goldGoalProgress)]);

    const account = pendingIds(GoalKind.account, reachedAccount, observed, sent.current);
    const golden = pendingIds(GoalKind.gold, reachedGold, observed, sent.current);
    const signature = `${account.map(String).join(',')}|${golden.map(String).join(',')}`;

    useEffect(() => {
        const send = (kind: GoalKind, ids: Guid[]) => viewModel.record(command, workspaceId, kind, ids, sent.current);
        void (async () => {
            await send(GoalKind.account, account);
            await send(GoalKind.gold, golden);
        })();
    }, [signature]);

    return null;
});
