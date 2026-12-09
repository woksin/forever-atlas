// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { type CommandFeedback, idleFeedback, performCommand } from '../../../../Design/Commands/commandFeedback';
import type { LinkOpportunityLedgerEntry } from '../Linking/Linking';
import type { UnlinkOpportunityLedgerEntry } from '../Unlinking/Unlinking';

/** Links and unlinks ledger entries of one plan and keeps the busy and refusal state of those commands. */
@injectable()
export class PlanLedgerViewModel {
    readonly command: CommandFeedback = idleFeedback();

    get busy() {
        return this.command.busy;
    }

    get error() {
        return this.command.errors.length > 0 ? this.command.errors[0] : undefined;
    }

    async submit(command: LinkOpportunityLedgerEntry | UnlinkOpportunityLedgerEntry, ledgerEntryId: string, failure: string) {
        // The old hook reported only the sentence, never the server's refusal text.
        await performCommand(this.command, async () => {
            command.ledgerEntryId = ledgerEntryId;
            const outcome = await command.execute();
            return { isSuccess: outcome.isSuccess, validationResults: undefined };
        }, failure);
    }
}
