// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../../Design/Commands/commandFeedback';
import type { OpportunityCandidate } from '../../Candidates/Candidates';
import type { AdoptOpportunityPlan } from './Adopting';

/** Adopts one opportunity as a plan. A plan is adopted once per form, so a success locks the form. */
@injectable()
export class AdoptPlanFormViewModel {
    readonly command: CommandFeedback = idleFeedback();
    submitted = false;

    get busy() {
        return this.command.busy;
    }

    get error() {
        return this.command.errors.join(' ') || undefined;
    }

    get locked() {
        return this.command.busy || this.submitted;
    }

    async adopt(command: AdoptOpportunityPlan, row: OpportunityCandidate, quantity: string, budget: string, failure: string) {
        const entered = Number(quantity);
        const itemClaims = row.itemNumber != null && entered > 0 ? [{ itemId: row.itemNumber, quantity: entered }] : [];
        this.submitted = await performCommand(this.command, () => {
            command.workspaceId = row.workspaceId;
            command.marketKey = row.marketKey;
            command.candidateKey = row.id;
            command.expectedVersion = row.version;
            command.itemClaims = itemClaims;
            command.goldBudgetCopper = Number(budget);
            return command.execute();
        }, failure);
    }
}
