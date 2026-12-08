// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand, type CommandOutcome } from '../../../../Design/Commands/commandFeedback.ts';

export interface ClearGearTargetCommand {
    workspaceId: Guid;
    characterId: Guid;
    slot: number;
    itemId: number;
    execute: () => Promise<CommandOutcome>;
}

/** Owns the board's one in-flight clear, so a second click waits for the first. */
export class GearTargetBoardViewModel {
    readonly clearing = idleFeedback();

    async clear(command: ClearGearTargetCommand, workspaceId: Guid, characterId: Guid, target: { slot: number; itemId: number }, fallback: string) {
        if (this.clearing.busy) return false;
        return performCommand(this.clearing, () => {
            command.workspaceId = workspaceId;
            command.characterId = characterId;
            command.slot = target.slot;
            command.itemId = target.itemId;
            return command.execute();
        }, fallback);
    }
}
