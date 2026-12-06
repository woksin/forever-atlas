// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Checkbox, FormControlLabel, Stack, TextField, Typography } from '@mui/material';
import { applyBulkEdit, maxBulkChanges, useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { ReturnReminder, ReturnTimer } from './Reading/Reading';
import { ReconcileAgenda } from './Reconciling/Reconciling';
import { welcomeBackText } from './welcomeBackText';

interface ReturnAgendaProps {
    workspaceId: Guid;
    reminders?: readonly ReturnReminder[] | null;
    timers?: readonly ReturnTimer[] | null;
    busy: boolean;
    onBusy: (busy: boolean) => void;
    onApplied: (correlationIds: string[]) => void;
}

export const ReturnAgenda = ({ workspaceId, reminders, timers, busy, onBusy, onApplied }: ReturnAgendaProps) => {
    const text = useTranslation(welcomeBackText);
    const { dateTime, fill } = useMessageFormat();
    const [command] = ReconcileAgenda.use();
    const selection = useBulkSelection();
    const [draft, setDraft] = useState('');
    const [error, setError] = useState<string>();
    const reminderKey = (id: Guid) => `reminder:${id}`;
    const timerKey = (id: Guid) => `timer:${id}`;
    const selectedReminders = (reminders ?? []).filter(row => selection.has(reminderKey(row.id)));
    const selectedTimers = (timers ?? []).filter(row => row.editable && selection.has(timerKey(row.id)));
    const count = selectedReminders.length + selectedTimers.length;
    const date = new Date(draft);

    const apply = async (redate: boolean) => {
        if (busy || count === 0 || count > maxBulkChanges || (redate && !(+date > Date.now()))) return;
        onBusy(true);
        setError(undefined);
        try {
            let correlationIds: string[] = [];
            const result = await applyBulkEdit(() => {
                command.workspaceId = workspaceId;
                command.reminders = selectedReminders.map(row => ({ id: row.id, expectedDueAt: row.dueAt, occurrenceDueAt: row.occurrenceDueAt ?? undefined }));
                command.timers = selectedTimers.map(row => ({ id: row.id, readyAt: row.at, recordedAt: row.recordedAt }));
                command.redateTo = redate ? date : undefined;
                return command.execute();
            }, text.failed, ids => correlationIds = ids);
            if (result.error) setError(result.error);
            else { selection.clear(); onApplied(correlationIds); }
        } finally {
            onBusy(false);
        }
    };
    const check = (key: string, label: string) => <FormControlLabel key={key} label={label} control={
        <Checkbox checked={selection.has(key)} disabled={busy || (!selection.has(key) && count >= maxBulkChanges)} onChange={() => selection.toggle(key)} />
    } />;

    return <Stack spacing={1}>
        {(reminders == null || timers == null) && <Alert severity='warning'>{text.unavailable}</Alert>}
        {reminders?.length === 0 && timers?.length === 0 && <Typography>{text.empty}</Typography>}
        {(!!reminders?.length || timers?.some(row => row.editable)) && <Typography>{fill(text.agendaHelp, { max: maxBulkChanges })}</Typography>}
        {reminders?.map(row => check(reminderKey(row.id), fill(text.reminder, { label: row.text, at: dateTime(row.dueAt) })))}
        {timers?.map(row => {
            const label = fill(text.timer, { name: row.characterName, label: row.label, at: dateTime(row.at) });
            return row.editable ? check(timerKey(row.id), label) : <Typography key={timerKey(row.id)}>{label} · {text.readOnly}</Typography>;
        })}
        {count > 0 && <Stack spacing={1} sx={{ alignItems: 'start' }}>
            <Button variant='outlined' disabled={busy} onClick={() => void apply(false)}>{text.dismiss}</Button>
            <TextField type='datetime-local' size='small' label={text.newDate} value={draft} disabled={busy}
                slotProps={{ inputLabel: { shrink: true } }} onChange={event => setDraft(event.target.value)} />
            <Button variant='outlined' disabled={busy || !(+date > Date.now())} onClick={() => void apply(true)}>{text.redate}</Button>
        </Stack>}
        {error && <Alert severity='error'>{error}</Alert>}
    </Stack>;
};
