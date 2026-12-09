// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { LedgerLine } from '../../Statement/Statement';
import type { DismissDuplicateCandidate } from '../Dismissing/Dismissing';
import type { LinkCashFlows } from '../Linking/Linking';

/** The user's choice on one duplicate candidate pair: keep one record counted, or mark the pair as different movements. */
export class CandidateActionsViewModel {
    feedback = idleFeedback();

    // The user chooses which record stays counted; the other is excluded and keeps its provenance.
    keep(command: LinkCashFlows, workspaceId: string, primary: LedgerLine, secondary: LedgerLine, failure: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.primaryKey = primary.key;
            command.secondaryKey = secondary.key;
            return command.execute();
        }, failure);
    }

    dismiss(command: DismissDuplicateCandidate, workspaceId: string, first: LedgerLine, second: LedgerLine, failure: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.firstKey = first.key;
            command.secondKey = second.key;
            return command.execute();
        }, failure);
    }
}
