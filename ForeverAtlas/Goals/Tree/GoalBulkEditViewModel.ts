// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { applyBulkEdit } from '../../Design/BulkEdit/bulkEdit';
import type { ApplyGoalBulkEdit } from './BulkEditing/BulkEditing';
import { GoalBulkEditAction } from './BulkEditing/GoalBulkEditAction';

export type GoalBulkAction = 'owners' | 'done' | 'archive';

const actions: Record<GoalBulkAction, GoalBulkEditAction> = {
    owners: GoalBulkEditAction.owners,
    done: GoalBulkEditAction.done,
    archive: GoalBulkEditAction.archive,
};

/** What one confirmed bulk step changes: the goals that are not skipped, and the new owners (none for the whole workspace). */
export interface GoalBulkStep {
    workspaceId: Guid;
    action: GoalBulkAction;
    goals: readonly string[];
    owners: readonly string[];
}

/** Sends one bulk step of the goal tree as a single command, so every goal changes or none does. */
export class GoalBulkEditViewModel {
    /** Fills and executes the command; `expect` gets its correlation for the "Undo all" offer. A refusal keeps the server's messages. */
    apply(command: ApplyGoalBulkEdit, step: GoalBulkStep, failure: string, expect: (correlationIds: string[]) => void) {
        command.workspaceId = step.workspaceId;
        command.action = actions[step.action];
        command.goals = step.goals.map(id => Guid.parse(id));
        command.owners = step.owners.map(id => Guid.parse(id));
        return applyBulkEdit(() => command.execute(), failure, expect);
    }
}
