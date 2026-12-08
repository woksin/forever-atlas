// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { RepriceFarmSessionLoot } from '../Repricing/Repricing';

@injectable()
export class SessionDetailViewModel {
    readonly feedback = idleFeedback();

    get busy() { return this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    reprice(command: RepriceFarmSessionLoot, sessionId: unknown, failure: string) {
        return performCommand(this.feedback, () => {
            command.sessionId = sessionId as never;
            return command.execute();
        }, failure);
    }
}
