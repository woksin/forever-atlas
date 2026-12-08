// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import { LoadSampleFarmSessions } from './Sampling';

@injectable()
export class LoadSampleSessionsViewModel {
    readonly feedback = idleFeedback();

    get busy() { return this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    load(command: LoadSampleFarmSessions, workspaceId: string, characterId: string | undefined, failure: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = Guid.parse(workspaceId) as never;
            command.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            return command.execute();
        }, failure);
    }
}
