// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { trackCommand } from './commandRun';
import type { AdvanceReminder } from './Reminders/Advancing/Advancing';
import type { CompleteReminder } from './Reminders/Completing/Completing';
import type { SnoozeReminder } from './Reminders/Snoozing/Snoozing';
import type { RemoveCharacterTimer } from './Timers/Removing/Removing';

/** Owns the busy and refused state of the commands one agenda row issues: removing a timer, snoozing, advancing or completing a reminder. */
export class AgendaRowViewModel {
    busy = false;
    error: string | undefined = undefined;

    removeTimer(command: RemoveCharacterTimer, timerId: Guid, failure: string) {
        return trackCommand(this, () => {
            command.timerId = timerId as never;
            return command.execute();
        }, failure);
    }

    snooze(command: SnoozeReminder, reminderId: Guid, until: Date, occurrenceDueAt: Date | undefined, failure: string) {
        return trackCommand(this, () => {
            command.reminderId = reminderId as never;
            command.until = until;
            command.occurrenceDueAt = occurrenceDueAt;
            return command.execute();
        }, failure);
    }

    advance(command: AdvanceReminder, reminderId: Guid, occurrenceDueAt: Date, skip: boolean, failure: string) {
        return trackCommand(this, () => {
            command.reminderId = reminderId as never;
            command.occurrenceDueAt = occurrenceDueAt;
            command.skip = skip;
            return command.execute();
        }, failure);
    }

    complete(command: CompleteReminder, reminderId: Guid, failure: string) {
        return trackCommand(this, () => {
            command.reminderId = reminderId as never;
            return command.execute();
        }, failure);
    }
}
