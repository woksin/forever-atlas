// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { LinkFarmSessionToRoute } from './LinkingSession';

@injectable()
export class SessionLinkFormViewModel {
    readonly feedback = idleFeedback();

    get busy() { return this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    /** Executes the filled-in command, then clears its values whatever the outcome. */
    async link(command: LinkFarmSessionToRoute, clear: () => void, failure: string) {
        try {
            return await performCommand(this.feedback, () => command.execute(), failure);
        } finally {
            clear();
        }
    }
}
