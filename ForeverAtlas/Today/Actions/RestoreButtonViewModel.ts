// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand } from '../../Design/Commands/commandFeedback';
import type { RestoreActivity } from './Restoring/Restoring';

/** Tracks bringing one hidden activity back into the suggestions. */
export class RestoreButtonViewModel {
    readonly feedback = idleFeedback();

    get busy() {
        return this.feedback.busy;
    }

    async restore(command: RestoreActivity, workspaceId: Guid, activityKey: string, failure: string, onChanged: () => void) {
        const restored = await performCommand(this.feedback, () => {
            command.workspaceId = workspaceId;
            command.activityKey = activityKey;
            return command.execute();
        }, failure);
        if (restored) onChanged();
    }
}
