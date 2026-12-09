// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import { FarmCostCategory } from '../FarmCostCategory';
import type { RecordFarmLoot } from '../RecordingLoot/RecordingLoot';
import type { RecordFarmRawGold } from '../RecordingGold/RecordingGold';
import type { RecordFarmCost } from '../RecordingCost/RecordingCost';
import type { AddFarmSessionNote } from '../Noting/Noting';

/** A session lifecycle command (pause, resume, end) that only needs the session. */
export interface SessionTransition {
    sessionId: unknown;
    execute: () => Promise<{ isSuccess: boolean }>;
}

/** Issues the commands recorded against one open session and keeps their busy and refusal state. */
@injectable()
export class OpenSessionViewModel {
    readonly feedback = idleFeedback();

    get busy() { return this.feedback.busy; }
    get error() { return this.feedback.errors.join(' ') || undefined; }

    transition(command: SessionTransition, sessionId: unknown, failure: string) {
        return performCommand(this.feedback, () => {
            command.sessionId = sessionId as never;
            return command.execute();
        }, failure);
    }

    recordLoot(command: RecordFarmLoot, sessionId: unknown, item: { itemId: number; itemName: string }, quantity: number, failure: string) {
        return performCommand(this.feedback, () => {
            command.sessionId = sessionId as never;
            command.itemId = item.itemId;
            command.itemName = item.itemName;
            command.quantity = quantity;
            return command.execute();
        }, failure);
    }

    recordGold(command: RecordFarmRawGold, sessionId: unknown, amount: number, failure: string) {
        return performCommand(this.feedback, () => {
            command.sessionId = sessionId as never;
            command.amount = amount as never;
            return command.execute();
        }, failure);
    }

    recordCost(command: RecordFarmCost, sessionId: unknown, category: FarmCostCategory, amount: number, failure: string) {
        return performCommand(this.feedback, () => {
            command.sessionId = sessionId as never;
            command.category = category;
            command.amount = amount as never;
            command.description = undefined as never;
            return command.execute();
        }, failure);
    }

    addNote(command: AddFarmSessionNote, workspaceId: unknown, sessionId: unknown, text: string, failure: string) {
        return performCommand(this.feedback, () => {
            command.workspaceId = workspaceId as never;
            command.sessionId = sessionId as never;
            command.text = text;
            return command.execute();
        }, failure);
    }
}
