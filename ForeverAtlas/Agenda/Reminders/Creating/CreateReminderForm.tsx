// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { StickyPrimaryAction } from '../../../Design/StickyPrimaryAction';
import { CreateReminder } from './Creating';
import { CreateRecurringReminder } from '../Recurring/Recurring';
import { AgendaText, agendaText } from '../../agendaText';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fromLocalInput } from '../../../Farming/money';

type Repeat = 'none' | 'daily' | 'weekly' | 'everyDays';

interface ScheduleInput {
    repeat: Repeat;
    dueText: string;
    everyDays: string;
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
    const days = repeat === 'daily' ? 1 : repeat === 'weekly' ? 7 : Number(everyDays);
    const rule = readRecurrence(dueText, timeZoneId, days);
    return rule ? { type: 'repeat' as const, rule } : undefined;
};

const ScheduleFields = ({ value, onChange, form }: {
    value: ScheduleInput;
    onChange: (value: ScheduleInput) => void;
    form: AgendaText['reminderForm'];
}) => {
    const { repeat, dueText, timeZoneId, everyDays } = value;
    return (
        <>
            <TextField select size='small' label={form.repeat} value={repeat} onChange={e => onChange({ ...value, repeat: e.target.value as Repeat })} sx={{ minWidth: 140 }}>
                <MenuItem value='none'>{form.once}</MenuItem>
                <MenuItem value='daily'>{form.daily}</MenuItem>
                <MenuItem value='weekly'>{form.weekly}</MenuItem>
                <MenuItem value='everyDays'>{form.everyDays}</MenuItem>
            </TextField>
            <TextField size='small' type='datetime-local' label={repeat === 'none' ? form.due : form.starts} value={dueText} onChange={e => onChange({ ...value, dueText: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
            {repeat === 'everyDays' && <TextField size='small' type='number' label={form.interval} value={everyDays} onChange={e => onChange({ ...value, everyDays: e.target.value })} slotProps={{ htmlInput: { min: 1, max: 365, step: 1 } }} />}
            {repeat !== 'none' && <TextField size='small' label={form.zone} value={timeZoneId} onChange={e => onChange({ ...value, timeZoneId: e.target.value })} slotProps={{ htmlInput: { maxLength: 128 } }} />}
        </>
    );
};

interface CreateReminderFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    autoFocus?: boolean;
    onSaved?: () => void;
}

export const CreateReminderForm = ({ workspaceId, characters, initialCharacterId = '', autoFocus, onSaved }: CreateReminderFormProps) => {
    const [command] = CreateReminder.use();
    const [recurring] = CreateRecurringReminder.use();
    const runner = useCommandRunner();
    const { reminderForm: form } = useTranslation(agendaText);
    const [characterId, setCharacterId] = useState(initialCharacterId);
    const [text, setText] = useState('');
    const [schedule, setSchedule] = useState<ScheduleInput>(() => ({
        repeat: 'none', dueText: '', everyDays: '2', timeZoneId: Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC',
    }));
    const timing = readTiming(schedule);
    const valid = !!text.trim() && !!timing;

    const create = async () => {
        if (!timing || !text.trim()) return;
        const done = await runner.run(() => {
            const target = timing.type === 'once' ? command : recurring;
            target.workspaceId = Guid.parse(workspaceId) as never;
            target.characterId = (characterId ? Guid.parse(characterId) : undefined) as never;
            target.text = text.trim();
            if (timing.type === 'once') {
                command.dueAt = timing.dueAt;
                return command.execute();
            }
            recurring.recurrence = timing.rule;
            return recurring.execute();
        }, form.failed);
        if (done) {
            setText('');
            onSaved?.();
        }
    };

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', '& > .MuiTextField-root, & > .MuiButton-root': { width: { xs: '100%', sm: 'auto' } } }}>
            <TextField select size='small' label={form.character} value={characterId} onChange={e => setCharacterId(e.target.value)} sx={{ minWidth: 170 }}>
                <MenuItem value=''>{form.account}</MenuItem>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <TextField autoFocus={autoFocus} size='small' label={form.text} value={text} onChange={e => setText(e.target.value)} sx={{ flexGrow: 1, minWidth: 240 }} slotProps={{ htmlInput: { maxLength: 300 } }} />
            <ScheduleFields value={schedule} onChange={setSchedule} form={form} />
            <StickyPrimaryAction><Button variant='contained' disabled={runner.busy || !valid} onClick={create}>{form.add}</Button></StickyPrimaryAction>
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};
