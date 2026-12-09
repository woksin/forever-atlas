// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { applyBulkEdit } from '../../Design/BulkEdit/bulkEdit';
import type { ApplyReminderBulkEdit } from './BulkEditing/BulkEditing';
import { ReminderBulkEditAction } from './BulkEditing/ReminderBulkEditAction';

export type ReminderBulkAction = 'close' | 'snooze' | 'character';

const actions: Record<ReminderBulkAction, ReminderBulkEditAction> = {
    close: ReminderBulkEditAction.close,
    snooze: ReminderBulkEditAction.snooze,
    character: ReminderBulkEditAction.character,
};

/** One reminder of a confirmed bulk step: when it is due again if snoozed, and the occurrence shown if it repeats. */
export interface ReminderBulkStepRow {
    id: string;
    until?: Date;
    occurrenceDueAt?: Date;
}

/** What one confirmed bulk step changes: the reminders that are not skipped, and the new character (none for the whole workspace). */
export interface ReminderBulkStep {
    workspaceId: Guid;
    action: ReminderBulkAction;
    characterId?: string;
    reminders: readonly ReminderBulkStepRow[];
}

/** Sends one bulk step of the reminders as a single command, so every reminder changes or none does. */
export class ReminderBulkEditViewModel {
    /** Fills and executes the command; `expect` gets its correlation for the "Undo all" offer. A refusal keeps the server's messages. */
    apply(command: ApplyReminderBulkEdit, step: ReminderBulkStep, failure: string, expect: (correlationIds: string[]) => void) {
        command.workspaceId = step.workspaceId;
        command.action = actions[step.action];
        command.characterId = (step.characterId ? Guid.parse(step.characterId) : undefined) as never;
        command.reminders = step.reminders.map(row => ({ id: Guid.parse(row.id), until: row.until, occurrenceDueAt: row.occurrenceDueAt })) as never;
        return applyBulkEdit(() => command.execute(), failure, expect);
    }
}
