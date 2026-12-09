// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetAvailabilityPolicy } from './Policy';

/** Owns the feedback of saving the availability policy; the policy itself is read from the workspace's read model. */
@injectable()
export class AvailabilityPolicyEditorViewModel {
    readonly saving = idleFeedback();

    get busy() {
        return this.saving.busy;
    }

    get errors() {
        return this.saving.errors;
    }

    save(command: SetAvailabilityPolicy, workspaceId: SetAvailabilityPolicy['workspaceId'],
        countMailAttachments: boolean, countUnsoldListings: boolean, failure: string) {
        return performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            command.countMailAttachments = countMailAttachments;
            command.countUnsoldListings = countUnsoldListings;
            return command.execute();
        }, failure);
    }
}
