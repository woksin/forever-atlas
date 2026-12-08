// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { LedgerLine } from '../../Statement/Statement';
import type { UnlinkCashFlows } from '../Unlinking/Unlinking';

/** Takes back the link that excluded one record as a duplicate. */
export class UnlinkButtonViewModel {
    feedback = idleFeedback();

    unlink(command: UnlinkCashFlows, workspaceId: string, line: LedgerLine, failure: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.secondaryKey = line.key;
            return command.execute();
        }, failure);
    }
}
