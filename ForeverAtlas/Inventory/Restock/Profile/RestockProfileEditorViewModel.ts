// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';

type Command = { execute: Parameters<typeof performCommand>[1] };

/** Owns the feedback of saving one character's restock targets. The drafts stay with the editor's fields. */
@injectable()
export class RestockProfileEditorViewModel {
    readonly saving = idleFeedback();

    get busy() {
        return this.saving.busy;
    }

    get succeeded() {
        return this.saving.succeeded;
    }

    get errors() {
        return this.saving.errors;
    }

    save(command: Command, failure: string) {
        return performCommand(this.saving, () => command.execute(), failure);
    }
}
