// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import { trackCommand } from '../../commandRun';
import type { CreateRecurringReminder } from '../Recurring/Recurring';
import type { CreateReminder } from './Creating';

/** When a new reminder is due: once, or on a repeating rule. */
export type ReminderTiming =
    | { type: 'once'; dueAt: Date }
    | { type: 'repeat'; rule: CreateRecurringReminder['recurrence'] };

/** Owns the busy and refused state of creating a reminder, and which of the two commands it runs. */
export class CreateReminderFormViewModel {
    busy = false;
    error: string | undefined = undefined;

    create(once: CreateReminder, recurring: CreateRecurringReminder, workspaceId: string, characterId: string, text: string,
        timing: ReminderTiming, failure: string) {
        return trackCommand(this, () => {
            const target = timing.type === 'once' ? once : recurring;
            target.workspaceId = Guid.parse(workspaceId) as never;
            target.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            target.text = text.trim();
            if (timing.type === 'once') {
                once.dueAt = timing.dueAt;
                return once.execute();
            }
            recurring.recurrence = timing.rule;
            return recurring.execute();
        }, failure);
    }
}
