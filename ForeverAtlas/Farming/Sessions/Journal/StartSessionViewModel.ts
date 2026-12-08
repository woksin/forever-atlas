// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import { StartFarmSession } from '../Starting/Starting';

@injectable()
export class StartSessionViewModel {
    readonly feedback = idleFeedback();

    get busy() { return this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    start(command: StartFarmSession, workspaceId: string, characterId: string, routeId: string, failure: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            command.routeId = (routeId || undefined) as never;
            return command.execute();
        }, failure);
    }
}
