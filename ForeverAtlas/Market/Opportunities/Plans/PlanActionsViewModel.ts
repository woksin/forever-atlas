// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { AbandonOpportunityPlan } from './Abandoning/Abandoning';
import type { CompleteOpportunityPlan } from './Completing/Completing';
import type { MarkOpportunityPlanStale } from './Expiring/Expiring';

type PlanCommand = AbandonOpportunityPlan | CompleteOpportunityPlan | MarkOpportunityPlanStale;

/** Moves a saved plan to its next state and keeps the busy and refusal state of that command. */
@injectable()
export class PlanActionsViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    get error() {
        return this.command.errors.join(' ') || undefined;
    }

    transition(command: PlanCommand, workspaceId: Guid, planId: Guid, failure: string) {
        return performCommand(this.command, () => {
            command.workspaceId = workspaceId;
            command.planId = planId;
            return command.execute();
        }, failure);
    }
}
