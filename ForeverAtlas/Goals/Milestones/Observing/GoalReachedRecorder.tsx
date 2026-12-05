// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';
import { Guid } from '@cratis/fundamentals';
import { GoldGoalStatus } from '../../Gold/GoldGoalStatus';
import { GoldGoalsInWorkspace } from '../../Gold/Progress/Progress';
import { GoalState } from '../../Tree/Overview/GoalState';
import { GoalTreeInWorkspace } from '../../Tree/Overview/Overview';
import { GoalKind } from '../GoalKind';
import { GoalMilestonesInWorkspace } from '../Listing/Listing';
import { RecordGoalsReached } from './Observing';

/**
 * Renders nothing. While the app is open it records goals it sees reached (once each), because a goal's state is composed
 * on read and nothing else keeps the time it was first seen reached. Demo workspaces record nothing.
 */
export const GoalReachedRecorder = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const [tree] = GoalTreeInWorkspace.use({ workspaceId });
    const [gold] = GoldGoalsInWorkspace.use({ workspaceId });
    const [milestones] = GoalMilestonesInWorkspace.use({ workspaceId });
    const [command] = RecordGoalsReached.use();
    const sent = useRef(new Set<string>());

    const ready = !isDemo && tree.isSuccess && tree.isReady && gold.isSuccess && gold.isReady && milestones.isSuccess && milestones.isReady;
    const known = new Set(milestones.data.filter(milestone => milestone.reachedObservedAt != null).map(milestone => `${milestone.kind}:${milestone.goalId.toString()}`));
    const pending = (kind: GoalKind, ids: Guid[]) => ids.filter(id => !known.has(`${kind}:${id.toString()}`) && !sent.current.has(`${kind}:${id.toString()}`));
    const account = ready ? pending(GoalKind.account, (tree.data[0]?.goals ?? []).filter(goal => goal.state === GoalState.reached).map(goal => goal.goalId)) : [];
    const golden = ready ? pending(GoalKind.gold, (gold.data[0]?.goals ?? []).filter(goal => goal.status === GoldGoalStatus.reached).map(goal => goal.goalId)) : [];
    const signature = `${account.map(String).join(',')}|${golden.map(String).join(',')}`;

    useEffect(() => {
        const send = async (kind: GoalKind, ids: Guid[]) => {
            if (!ids.length) return;
            ids.forEach(id => sent.current.add(`${kind}:${id.toString()}`));
            try {
                command.workspaceId = workspaceId;
                command.kind = kind;
                command.goalIds = ids;
                await command.execute();
            } catch {
                // Best effort: a failed record is tried again after the next load.
                ids.forEach(id => sent.current.delete(`${kind}:${id.toString()}`));
            }
        };
        void (async () => {
            await send(GoalKind.account, account);
            await send(GoalKind.gold, golden);
        })();
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [signature]);

    return null;
};
