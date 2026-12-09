// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { DeleteWorkspace } from './Deletion';

/** The phrase the user must type before workspace deletion is offered. */
export const deletionPhrase = 'DELETE';

type DeletionState = 'idle' | 'deleting' | 'done' | 'failed';

/** Owns the confirmation phrase and the progress of one workspace deletion. */
export class WorkspaceDeletionViewModel {
    confirmation = '';
    state: DeletionState = 'idle';

    get locked() {
        return this.state === 'deleting' || this.state === 'done';
    }

    get canDelete() {
        return this.confirmation === deletionPhrase && !this.locked;
    }

    confirm(value: string) {
        this.confirmation = value;
    }

    /** Deletes only when the phrase is confirmed; the phrase is cleared whatever the outcome. */
    async remove(command: DeleteWorkspace, id: Guid, deleted: () => void) {
        this.state = 'deleting';
        try {
            command.workspaceId = id;
            command.confirmation = this.confirmation;
            const result = await command.execute();
            if (result.isSuccess) deleted();
            this.state = result.isSuccess ? 'done' : 'failed';
        } catch {
            this.state = 'failed';
        }
        this.confirmation = '';
    }
}
