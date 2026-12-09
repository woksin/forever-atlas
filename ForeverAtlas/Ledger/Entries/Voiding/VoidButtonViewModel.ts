// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { LedgerLine } from '../../Statement/Statement';
import type { VoidLedgerEntry } from './Voiding';

/** Voids one manually recorded ledger entry. */
export class VoidButtonViewModel {
    feedback = idleFeedback();

    voidEntry(command: VoidLedgerEntry, line: LedgerLine, failure: string) {
        return performCommand(this.feedback, () => {
            command.entryId = line.originId as never;
            return command.execute();
        }, failure);
    }
}
