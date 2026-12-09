// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand, type CommandOutcome } from '../../../../Design/Commands/commandFeedback.ts';

export interface AssignScaleCommand {
    workspaceId: Guid;
    characterId: Guid;
    scaleId: Guid | undefined;
    execute: () => Promise<CommandOutcome>;
}

/** Owns choosing which scale a character is compared against; an empty id clears the choice. */
export class ScaleAssignmentViewModel {
    readonly assigning = idleFeedback();

    async assign(command: AssignScaleCommand, workspaceId: Guid, characterId: Guid, scaleId: string, fallback: string) {
        if (this.assigning.busy) return false;
        return performCommand(this.assigning, () => {
            command.workspaceId = workspaceId;
            command.characterId = characterId;
            command.scaleId = scaleId ? Guid.parse(scaleId) : undefined;
            return command.execute();
        }, fallback);
    }
}
