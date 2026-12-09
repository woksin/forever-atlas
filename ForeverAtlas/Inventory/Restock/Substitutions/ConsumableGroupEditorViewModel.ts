// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';

type Command = { execute: Parameters<typeof performCommand>[1] };

/** Owns the confirmation step and the feedback of saving or removing one consumable group. */
@injectable()
export class ConsumableGroupEditorViewModel {
    confirming = false;
    readonly saving = idleFeedback();
    readonly removing = idleFeedback();

    get busy() {
        return this.saving.busy || this.removing.busy;
    }

    /** The server's refusals as one sentence, when there are any. */
    get error() {
        return this.saving.errors.join(' ') || this.removing.errors.join(' ') || undefined;
    }

    askToRemove() {
        this.confirming = true;
    }

    cancelRemoval() {
        this.confirming = false;
    }

    save(command: Command, failure: string) {
        return performCommand(this.saving, () => command.execute(), failure);
    }

    remove(command: Command, failure: string) {
        return performCommand(this.removing, () => command.execute(), failure);
    }
}
