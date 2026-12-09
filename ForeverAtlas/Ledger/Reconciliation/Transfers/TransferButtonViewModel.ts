// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { LedgerLine } from '../../Statement/Statement';
import type { UnmarkInternalTransfer } from '../Unmarking/Unmarking';
import type { MarkInternalTransfer } from './Transfers';

/** Marks a cash flow as a transfer between your own characters, or takes the mark back. */
export class TransferButtonViewModel {
    feedback = idleFeedback();

    toggle(isTransfer: boolean, mark: MarkInternalTransfer, unmark: UnmarkInternalTransfer, workspaceId: string, line: LedgerLine, failure: string) {
        return performCommand(this.feedback, () => {
            const command = isTransfer ? unmark : mark;
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.lineKey = line.key;
            return command.execute();
        }, failure);
    }
}
