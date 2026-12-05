// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button } from '@mui/material';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkPreviewRow, BulkSelection, BulkStep, runBulkSteps } from '../../Design/BulkEdit/bulkEdit';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatInstant } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useGroupUndoToast } from '../../Workspaces/Changes/GroupUndoToast';
import { reminderDueAt } from '../agendaItems';
import { agendaText } from '../agendaText';
import { CompleteReminder } from './Completing/Completing';
import { Reminder } from './Listing/Listing';
import { SnoozeReminder } from './Snoozing/Snoozing';

type Action = 'close' | 'snooze';
type Planned = BulkPreviewRow & { reminder: Reminder };

const dayMs = 24 * 3600000;

interface ReminderBulkEditProps {
    workspaceId: Guid;
    /** The open reminders shown in the agenda. Timers, mail and other observed rows are never offered here. */
    reminders: readonly Reminder[];
    selection: BulkSelection;
    characters: CharacterNames;
}

/**
 * Bulk changes to the ticked reminders: close them, or snooze them a day. Each one is saved with its existing
 * single-reminder command, and the whole step gets one Undo (ADR 0189, ADR 0202).
 */
export const ReminderBulkEdit = ({ workspaceId, reminders, selection, characters }: ReminderBulkEditProps) => {
    const { bulk: text, until } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [complete] = CompleteReminder.use();
    const [snooze] = SnoozeReminder.use();
    const undoToast = useGroupUndoToast(workspaceId);
    const [action, setAction] = useState<Action>();
    // Fixed when the preview opens, so the previewed time is the saved time.
    const [openedAt, setOpenedAt] = useState(0);

    const selected = reminders.filter(reminder => selection.has(reminder.id.toString()));
    const instant = (at: Date) => formatInstant(at, until.unknown, locale);
    // The same rule as the single-row snooze: a repeating reminder is snoozed from its occurrence, not from now.
    const snoozedUntil = (reminder: Reminder) =>
        new Date((reminder.recurrence ? Math.max(openedAt, reminderDueAt(reminder).getTime()) : openedAt) + dayMs);
    const rows = !action ? [] : selected.map((reminder): Planned => {
        const due = fillTemplate(text.dueAt, { when: instant(reminderDueAt(reminder)) });
        return {
            reminder, key: reminder.id.toString(),
            label: `${characters.nameOf(reminder.characterId)} · ${reminder.text}`,
            before: reminder.recurrence ? `${due} · ${text.repeating}` : due,
            after: action === 'snooze' ? fillTemplate(text.dueAt, { when: instant(snoozedUntil(reminder)) })
                : reminder.recurrence ? text.stopped : text.closed,
        };
    });

    const stepFor = (reminder: Reminder): BulkStep => action === 'snooze' ? {
        label: reminder.text,
        run: () => {
            snooze.reminderId = reminder.id as never;
            snooze.until = snoozedUntil(reminder);
            snooze.occurrenceDueAt = reminder.recurrence ? new Date(reminder.dueAt) : undefined;
            return snooze.execute();
        },
    } : {
        label: reminder.text,
        run: () => {
            complete.reminderId = reminder.id as never;
            return complete.execute();
        },
    };
    const apply = async () => {
        const outcome = await runBulkSteps(rows.map(row => stepFor(row.reminder)), text.failed);
        undoToast.expect(outcome.correlationIds);
        return outcome;
    };
    const open = (next: Action) => {
        setOpenedAt(Date.now());
        setAction(next);
    };
    const close = (applied: boolean) => {
        setAction(undefined);
        if (applied) selection.clear();
    };

    return <>
        <BulkEditBar count={selected.length} onClear={selection.clear}>
            <Button size='small' variant='outlined' onClick={() => open('close')}>{text.close}</Button>
            <Button size='small' variant='outlined' onClick={() => open('snooze')}>{text.snooze}</Button>
        </BulkEditBar>
        {action && (
            <BulkEditDialog title={action === 'close' ? text.closeTitle : text.snoozeTitle} rows={rows} undoable
                onApply={apply} onClose={close} />
        )}
        {undoToast.element}
    </>;
};
