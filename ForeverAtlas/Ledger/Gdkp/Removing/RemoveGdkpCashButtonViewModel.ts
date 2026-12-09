// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { GdkpCashRow } from '../Listing/Listing';
import type { RemoveGdkpCash } from './Removing';

/** Two-step removal of one GDKP cash entry: ask, then remove. */
export class RemoveGdkpCashButtonViewModel {
    confirming = false;
    feedback = idleFeedback();

    ask() {
        this.confirming = true;
    }

    cancel() {
        this.feedback.errors = [];
        this.confirming = false;
    }

    remove(command: RemoveGdkpCash, workspaceId: string, entry: GdkpCashRow, failure: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.entryId = entry.id as never;
            return command.execute();
        }, failure);
    }
}
