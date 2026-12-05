// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useMemo, useRef } from 'react';
import type { QueryResultWithState } from '@cratis/arc/queries';
import type { Guid } from '@cratis/fundamentals';
import { GoldGoalStatus } from '../../Gold/GoldGoalStatus';
import { GoldGoalsInWorkspace } from '../../Gold/Progress/Progress';
import { goalKey, goldGoalProgress, treeGoalProgress, workspaceGoalOverview } from '../../goalProgress';
import { useReachedGoalNotifications } from '../../Notifications/useReachedGoalNotifications';
import { GoalTreeInWorkspace } from '../../Tree/Overview/Overview';
import { GoalKind } from '../GoalKind';
import { type GoalMilestone, GoalMilestonesInWorkspace } from '../Listing/Listing';
import { RecordGoalsReached } from './Observing';

const observedKeys = (milestones: QueryResultWithState<GoalMilestone[]>): ReadonlySet<string> | undefined =>
    milestones.isSuccess && milestones.isReady && milestones.isAuthorized
        ? new Set(milestones.data.filter(milestone => milestone.reachedObservedAt != null).map(milestone => goalKey(milestone.kind, milestone.goalId)))
        : undefined;

const pendingIds = (kind: GoalKind, goals: { goalId: Guid }[], observed: ReadonlySet<string> | undefined, sent: ReadonlySet<string>): Guid[] =>
    observed ? goals.map(goal => goal.goalId).filter(id => !observed.has(goalKey(kind, id)) && !sent.has(goalKey(kind, id))) : [];

/** Records first-seen milestones for the selected non-demo workspace, independent of browser alert opt-in. */
export const GoalReachedRecorder = ({ workspaceId }: { workspaceId: Guid }) => {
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
        const send = async (kind: GoalKind, ids: Guid[]) => {
            const unsent = ids.filter(id => !sent.current.has(goalKey(kind, id)));
            if (!unsent.length) return;
            unsent.forEach(id => sent.current.add(goalKey(kind, id)));
            let recorded = false;
            try {
                command.workspaceId = workspaceId;
                command.kind = kind;
                command.goalIds = unsent;
                recorded = (await command.execute()).isSuccess;
            } catch {
                // Best effort: pending observations can be tried again on the next load.
            }
            if (!recorded) unsent.forEach(id => sent.current.delete(goalKey(kind, id)));
        };
        void (async () => {
            await send(GoalKind.account, account);
            await send(GoalKind.gold, golden);
        })();
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [signature]);

    return null;
};
