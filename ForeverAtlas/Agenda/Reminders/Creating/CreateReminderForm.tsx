// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, NumberInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import '../../../Design/LabeledField.css';
import { useTranslation } from '@cratis/arc.react';
import { StickyPrimaryAction } from '../../../Design/StickyPrimaryAction';
import { CreateReminder } from './Creating';
import '../../agenda.css';
import { CreateRecurringReminder } from '../Recurring/Recurring';
import { AgendaText, agendaText } from '../../agendaText';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { CreateReminderFormViewModel } from './CreateReminderFormViewModel';
import { fromLocalInput } from '../../../Farming/money';

type Repeat = 'none' | 'daily' | 'weekly' | 'everyDays';

interface ScheduleInput {
    repeat: Repeat;
    dueText: string;
    everyDays: number | null;
    timeZoneId: string;
}

const validInterval = (days: number) => Number.isInteger(days) && days >= 1 && days <= 365;

const readRecurrence = (dueText: string, timeZoneId: string, intervalDays: number) => {
    const wallTime = /^(\d{4}-\d{2}-\d{2})T(\d{2}:\d{2})$/.exec(dueText);
    const zone = timeZoneId.trim();
    if (!wallTime) return;
    if (!zone || !validInterval(intervalDays)) return;
    return { startDate: wallTime[1], localTime: wallTime[2], timeZoneId: zone, intervalDays };
};

const readTiming = ({ repeat, dueText, timeZoneId, everyDays }: ScheduleInput) => {
    if (repeat === 'none') {
        const dueAt = fromLocalInput(dueText);
        return dueAt ? { type: 'once' as const, dueAt } : undefined;
    }
    const days = repeat === 'daily' ? 1 : repeat === 'weekly' ? 7 : everyDays ?? Number.NaN;
    const rule = readRecurrence(dueText, timeZoneId, days);
    return rule ? { type: 'repeat' as const, rule } : undefined;
};

const ScheduleFields = ({ value, onChange, form }: {
    value: ScheduleInput;
    onChange: (value: ScheduleInput) => void;
    form: AgendaText['reminderForm'];
}) => {
    const fieldId = useId();
    const { repeat, dueText, timeZoneId, everyDays } = value;
    return (
        <>
            <LabeledDropdown<Repeat> label={form.repeat} value={repeat} onChange={next => onChange({ ...value, repeat: next })} width='140px'
                options={[{ value: 'none', label: form.once }, { value: 'daily', label: form.daily }, { value: 'weekly', label: form.weekly }, { value: 'everyDays', label: form.everyDays }]} />
            <div className='labeled-field'>
                <label htmlFor={`${fieldId}-due`}>{repeat === 'none' ? form.due : form.starts}</label>
                <input id={`${fieldId}-due`} type='datetime-local' value={dueText} onChange={e => onChange({ ...value, dueText: e.target.value })} />
            </div>
            {repeat === 'everyDays' && <div className='labeled-field'>
                <label htmlFor={`${fieldId}-interval`}>{form.interval}</label>
                <NumberInput id={`${fieldId}-interval`} value={everyDays} onChange={next => onChange({ ...value, everyDays: next })} maximumFractionDigits={20} useGrouping={false} />
            </div>}
            {repeat !== 'none' && <LabeledTextInput label={form.zone} value={timeZoneId} maxLength={128} onChange={next => onChange({ ...value, timeZoneId: next })} />}
        </>
    );
};

interface CreateReminderFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    autoFocus?: boolean;
    /** Values to start the draft with; the user still reviews and submits. `dueText` is a datetime-local value. */
    prefill?: { text: string; dueText: string };
    onSaved?: () => void;
}

export const CreateReminderForm = withViewModel<CreateReminderFormViewModel, CreateReminderFormProps>(CreateReminderFormViewModel, ({ viewModel: runner, props }) => {
    const { workspaceId, characters, initialCharacterId = '', autoFocus, prefill, onSaved } = props;
    const [command] = CreateReminder.use();
    const [recurring] = CreateRecurringReminder.use();
    const { reminderForm: form } = useTranslation(agendaText);
    const [characterId, setCharacterId] = useState(initialCharacterId);
    const [text, setText] = useState(prefill?.text ?? '');
    const [schedule, setSchedule] = useState<ScheduleInput>(() => ({
        repeat: 'none', dueText: prefill?.dueText ?? '', everyDays: 2, timeZoneId: Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC',
    }));
    const timing = readTiming(schedule);
    const valid = !!text.trim() && !!timing;

    const create = async () => {
        if (!timing || !text.trim()) return;
        const done = await runner.create(command, recurring, workspaceId, characterId, text, timing, form.failed);
        if (done) {
            setText('');
            onSaved?.();
        }
    };

    return (
        <div className='agenda-fields'>
            <LabeledDropdown label={form.character} value={characterId} onChange={setCharacterId} width='170px'
                options={[{ value: '', label: form.account }, ...characters.options.map(option => ({ value: option.id, label: option.name }))]} />
            <LabeledTextInput autoFocus={autoFocus} className='agenda-grow' label={form.text} value={text} onChange={setText} maxLength={300} />
            <ScheduleFields value={schedule} onChange={setSchedule} form={form} />
            <StickyPrimaryAction><Button variant='solid' disabled={runner.busy || !valid} onClick={create}>{form.add}</Button></StickyPrimaryAction>
            {runner.error && <div role='alert'><Message severity='error' text={runner.error} live={false} /></div>}
        </div>
    );
});
