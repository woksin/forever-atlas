// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button, Checkbox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { maxBulkChanges, useBulkSelection } from '../../Design/BulkEdit/bulkEdit';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import type { ReturnReminder, ReturnTimer } from './Reading/Reading';
import { ReturnAgendaViewModel } from './ReturnAgendaViewModel';
import { ReconcileAgenda } from './Reconciling/Reconciling';
import { welcomeBackText } from './welcomeBackText';
import './ReturnAgenda.css';

interface ReturnAgendaProps {
    workspaceId: Guid;
    reminders?: readonly ReturnReminder[] | null;
    timers?: readonly ReturnTimer[] | null;
    busy: boolean;
    onBusy: (busy: boolean) => void;
    onApplied: (correlationIds: string[]) => void;
}

export const ReturnAgenda = withViewModel<ReturnAgendaViewModel, ReturnAgendaProps>(ReturnAgendaViewModel, ({ viewModel: agenda, props: { workspaceId, reminders, timers, busy, onBusy, onApplied } }) => {
    const text = useTranslation(welcomeBackText);
    const { dateTime, fill } = useMessageFormat();
    const [command] = ReconcileAgenda.use();
    const selection = useBulkSelection();
    const draftId = useId();
    const reminderKey = (id: Guid) => `reminder:${id}`;
    const timerKey = (id: Guid) => `timer:${id}`;
    const selectedReminders = (reminders ?? []).filter(row => selection.has(reminderKey(row.id)));
    const selectedTimers = (timers ?? []).filter(row => row.editable && selection.has(timerKey(row.id)));
    const count = selectedReminders.length + selectedTimers.length;
    const apply = (redate: boolean) => agenda.apply(command, {
        workspaceId, reminders: selectedReminders, timers: selectedTimers, redate, busy, failure: text.failed,
        onBusy, onApplied, clearSelection: selection.clear,
    });
    const check = (key: string, label: string) =>
        <Checkbox key={key} label={label} checked={selection.has(key)} disabled={busy || (!selection.has(key) && count >= maxBulkChanges)} onChange={() => selection.toggle(key)} />;

    return <div className='return-agenda'>
        {(reminders == null || timers == null) && <div role='alert'><Message severity='warn' text={text.unavailable} live={false} /></div>}
        {reminders?.length === 0 && timers?.length === 0 && <p className='return-agenda__text'>{text.empty}</p>}
        {(!!reminders?.length || timers?.some(row => row.editable)) && <p className='return-agenda__text'>{fill(text.agendaHelp, { max: maxBulkChanges })}</p>}
        {reminders?.map(row => check(reminderKey(row.id), fill(text.reminder, { label: row.text, at: dateTime(row.dueAt) })))}
        {timers?.map(row => {
            const label = fill(text.timer, { name: row.characterName, label: row.label, at: dateTime(row.at) });
            return row.editable ? check(timerKey(row.id), label) : <p key={timerKey(row.id)} className='return-agenda__text'>{label} · {text.readOnly}</p>;
        })}
        {count > 0 && <div className='return-agenda__redate'>
            <Button variant='outline' disabled={busy} label={text.dismiss} onClick={() => void apply(false)} />
            <div className='return-agenda__field'>
                <label htmlFor={draftId}>{text.newDate}</label>
                <input id={draftId} type='datetime-local' value={agenda.draft} disabled={busy} onChange={event => agenda.setDraft(event.target.value)} />
            </div>
            <Button variant='outline' disabled={busy || !agenda.canRedate()} label={text.redate} onClick={() => void apply(true)} />
        </div>}
        {agenda.error && <div role='alert'><Message severity='error' text={agenda.error} live={false} /></div>}
    </div>;
});
