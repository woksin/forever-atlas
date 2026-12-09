// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { idleFeedback, performCommand, type CommandOutcome } from '../../../../Design/Commands/commandFeedback.ts';

export interface SetGearTargetCommand {
    workspaceId: Guid;
    characterId: Guid;
    slot: number;
    itemId: number;
    execute: () => Promise<CommandOutcome>;
}

export interface TargetPiece { itemId: number; slot: number }

/** Owns one set card's "make these pieces targets" action: it stops at the first refusal, keeping pieces already added. */
export class ItemSetCardViewModel {
    readonly adding = idleFeedback();

    async makeTargets(command: SetGearTargetCommand, workspaceId: Guid, characterId: Guid, pieces: readonly TargetPiece[], fallback: string) {
        if (this.adding.busy) return false;
        return performCommand(this.adding, async () => {
            for (const piece of pieces) {
                command.workspaceId = workspaceId;
                command.characterId = characterId;
                command.slot = piece.slot;
                command.itemId = piece.itemId;
                const outcome = await command.execute();
                if (!outcome.isSuccess) return outcome;
            }
            return { isSuccess: true };
        }, fallback);
    }
}
