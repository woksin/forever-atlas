// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, MenuItem, TextField } from '@mui/material';
import { BulkCharacterSelect } from '../../Design/BulkEdit/BulkCharacterSelect';
import { BulkEditBar } from '../../Design/BulkEdit/BulkEditBar';
import { BulkEditDialog } from '../../Design/BulkEdit/BulkEditDialog';
import { BulkPreviewRow, BulkSelection, applyBulkEdit } from '../../Design/BulkEdit/bulkEdit';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatInstant } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import { ApplyBulkEdit } from '../../Workspaces/Changes/BulkEditing/BulkEditing';
import { BulkEditAction } from '../../Workspaces/Changes/BulkEditing/BulkEditAction';
import { useGroupUndoToast } from '../../Workspaces/Changes/GroupUndoToast';
import { reminderDueAt } from '../agendaItems';
import { agendaText } from '../agendaText';
import { Reminder } from './Listing/Listing';

type Action = 'close' | 'snooze' | 'character';
type Planned = BulkPreviewRow & { reminder: Reminder };

const dayMs = 24 * 3600000;

interface ReminderBulkEditProps {
    workspaceId: Guid;
    /** The open reminders shown in the agenda. Timers, mail and other observed rows are never offered here. */
    reminders: readonly Reminder[];
    selection: BulkSelection;
    characters: CharacterNames;
}

/** Previews the selected rows before applying one atomic change. */
export const ReminderBulkEdit = ({ workspaceId, reminders, selection, characters }: ReminderBulkEditProps) => {
    const { bulk: text, until } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [bulk, setBulk] = ApplyBulkEdit.use();
    const undoToast = useGroupUndoToast(workspaceId);
    const [action, setAction] = useState<Action>();
    const [target, setTarget] = useState<string[]>([]);
    const [wholeWorkspace, setWholeWorkspace] = useState(false);
    // Fixed when the preview opens, so the previewed time is the saved time.
    const [openedAt, setOpenedAt] = useState(0);

    const selected = reminders.filter(reminder => selection.has(reminder.id.toString()));
    const instant = (at: Date) => formatInstant(at, until.unknown, locale);
    // The same rule as the single-row snooze: a repeating reminder is snoozed from its occurrence, not from now.
    const snoozedUntil = (reminder: Reminder) =>
        new Date((reminder.recurrence ? Math.max(openedAt, reminderDueAt(reminder).getTime()) : openedAt) + dayMs);
    const rows = !action ? [] : selected.map((reminder): Planned => {
        const due = fillTemplate(text.dueAt, { when: instant(reminderDueAt(reminder)) });
        if (action === 'character') return {
            reminder, key: reminder.id.toString(), label: reminder.text,
            before: reminder.characterId ? characters.nameOf(reminder.characterId) : text.wholeWorkspace,
            after: wholeWorkspace ? text.wholeWorkspace : target[0] ? characters.nameOf(target[0]) : '',
            skip: (reminder.characterId?.toString() ?? '') === (wholeWorkspace ? '' : target[0]) ? text.sameCharacter : undefined,
        };
        return {
            reminder, key: reminder.id.toString(),
            label: `${characters.nameOf(reminder.characterId)} · ${reminder.text}`,
            before: reminder.recurrence ? `${due} · ${text.repeating}` : due,
            after: action === 'snooze' ? fillTemplate(text.dueAt, { when: instant(snoozedUntil(reminder)) })
                : reminder.recurrence ? text.stopped : text.closed,
        };
    });

    const apply = () => {
        setBulk({ workspaceId, action: action === 'close' ? BulkEditAction.reminderClose : action === 'snooze' ? BulkEditAction.reminderSnooze : BulkEditAction.reminderCharacter,
            characterId: action === 'character' && !wholeWorkspace && target[0] ? Guid.parse(target[0]) : undefined,
            reminders: rows.filter(row => !row.skip).map(({ reminder }) => ({ id: Guid.parse(reminder.id.toString()),
                until: action === 'snooze' ? snoozedUntil(reminder) : undefined,
                occurrenceDueAt: reminder.recurrence ? new Date(reminder.dueAt) : undefined })) });
        return applyBulkEdit(() => bulk.execute(), text.failed, undoToast.expect);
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
        <BulkEditBar count={selected.length} selection={selection} shown={reminders.map(reminder => reminder.id.toString())}>
            <Button size='small' variant='outlined' onClick={() => open('close')}>{text.close}</Button>
            <Button size='small' variant='outlined' onClick={() => open('snooze')}>{text.snooze}</Button>
            <Button size='small' variant='outlined' onClick={() => open('character')}>{text.changeCharacter}</Button>
        </BulkEditBar>
        {action && (
            <BulkEditDialog title={action === 'close' ? text.closeTitle : action === 'snooze' ? text.snoozeTitle : text.changeCharacter} rows={rows} undoable
                ready={action !== 'character' || wholeWorkspace || target.length > 0} onApply={apply} onClose={close}>
                {action === 'character' && <>
                    <TextField select size='small' label={text.changeCharacter} value={wholeWorkspace ? 'workspace' : 'character'}
                        onChange={event => setWholeWorkspace(event.target.value === 'workspace')}>
                        <MenuItem value='character'>{text.oneCharacter}</MenuItem>
                        <MenuItem value='workspace'>{text.wholeWorkspace}</MenuItem>
                    </TextField>
                    {!wholeWorkspace && <BulkCharacterSelect characters={characters} value={target} onChange={setTarget} />}
                </>}
            </BulkEditDialog>
        )}
        {undoToast.element}
    </>;
};
