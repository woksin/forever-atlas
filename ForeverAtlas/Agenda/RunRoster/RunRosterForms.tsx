import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, DatePickerInput, NumberInput, TextArea } from '@cratis/components/Common';
import { DateOnly } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import type { RunDetails } from './RunDetails';
import { RunRole } from './RunRole';
import { RunSlotStatus } from './RunSlotStatus';
import type { SlotDetails } from './SlotDetails';
import { runRosterText } from './runRosterText';

type FormProps<T> = { initial?: T; busy: boolean; onSave: (details: T) => void; onCancel: () => void };

const runDetails = (date: Date | null, instance: string, note: string, retentionDays: number | null): RunDetails | undefined =>
    date && retentionDays !== null ? { date: DateOnly.fromDate(date), instance, note, retentionDays } : undefined;

export const RunDetailsForm = ({ initial, today, busy, onSave, onCancel }: FormProps<RunDetails> & { today: string }) => {
    const text = useTranslation(runRosterText);
    const fieldId = useId();
    const [date, setDate] = useState<Date | null>((initial?.date ?? DateOnly.parse(today)).toDate());
    const [instance, setInstance] = useState(initial?.instance ?? '');
    const [note, setNote] = useState(initial?.note ?? '');
    const [retention, setRetention] = useState<number | null>(initial?.retentionDays ?? 30);
    const details = runDetails(date, instance, note, retention);
    return <form className='agenda-stack agenda-stack--tight' onSubmit={event => {
        event.preventDefault();
        if (!busy && details) onSave(details);
    }}>
        <div className='labeled-field'>
            <label id={`${fieldId}-date`}>{text.date}</label>
            <DatePickerInput aria-labelledby={`${fieldId}-date`} value={date} onChange={setDate} disabled={busy} />
        </div>
        <LabeledTextInput label={text.instance} value={instance} onChange={setInstance} required maxLength={120} disabled={busy} />
        <div className='labeled-field'>
            <label htmlFor={`${fieldId}-note`}>{text.note}</label>
            <TextArea id={`${fieldId}-note`} value={note} onChange={setNote} maxLength={1000} rows={2} disabled={busy} />
        </div>
        <div className='labeled-field'>
            <label htmlFor={`${fieldId}-retention`}>{text.retention}</label>
            <NumberInput id={`${fieldId}-retention`} value={retention} onChange={setRetention} description={text.retentionHelp}
                required min={1} max={2147483647} maximumFractionDigits={0} useGrouping={false} disabled={busy} />
        </div>
        <FormButtons save={text.saveRun} cancel={text.cancel} busy={busy} invalid={!details} onCancel={onCancel} />
    </form>;
};

export const useSlotChoices = () => {
    const text = useTranslation(runRosterText);
    return {
        roles: [
            { value: RunRole.tank, label: text.tank },
            { value: RunRole.healer, label: text.healer },
            { value: RunRole.damage, label: text.damage },
        ],
        statuses: [
            { value: RunSlotStatus.asked, label: text.asked },
            { value: RunSlotStatus.confirmed, label: text.confirmed },
            { value: RunSlotStatus.backup, label: text.backup },
        ],
    };
};

export const RunSlotForm = ({ initial, busy, onSave, onCancel }: FormProps<SlotDetails>) => {
    const text = useTranslation(runRosterText);
    const { roles, statuses } = useSlotChoices();
    const [role, setRole] = useState(initial?.role ?? RunRole.tank);
    const [name, setName] = useState(initial?.name ?? '');
    const [status, setStatus] = useState(initial?.status ?? RunSlotStatus.asked);
    const [bring, setBring] = useState(initial?.bring ?? '');
    return <form className='agenda-stack agenda-stack--tight' onSubmit={event => {
        event.preventDefault();
        if (!busy) onSave({ role, name, status, bring: bring || undefined });
    }}>
        <LabeledDropdown label={text.role} value={role} onChange={setRole} options={roles} disabled={busy} />
        <LabeledTextInput label={text.name} value={name} onChange={setName} required maxLength={96} disabled={busy} />
        <LabeledDropdown label={text.status} value={status} onChange={setStatus} options={statuses} disabled={busy} />
        <LabeledTextInput label={text.bring} value={bring} onChange={setBring} maxLength={240} disabled={busy} />
        <FormButtons save={text.saveSlot} cancel={text.cancel} busy={busy} onCancel={onCancel} />
    </form>;
};

const FormButtons = ({ save, cancel, busy, invalid, onCancel }: { save: string; cancel: string; busy: boolean; invalid?: boolean; onCancel: () => void }) =>
    <div className='agenda-inline'>
        <Button type='submit' size='small' disabled={busy || invalid}>{save}</Button>
        <Button type='button' size='small' variant='ghost' disabled={busy} onClick={onCancel}>{cancel}</Button>
    </div>;
