// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SaveFarmRouteVersion } from './SavingAuthored';

@injectable()
export class FarmRouteEditorViewModel {
    readonly feedback = idleFeedback();

    get busy() { return this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    /** Executes the filled-in command, then clears its values whatever the outcome. */
    async save(command: SaveFarmRouteVersion, clear: () => void, failure: string) {
        try {
            return await performCommand(this.feedback, () => command.execute(), failure);
        } finally {
            clear();
        }
    }
}
