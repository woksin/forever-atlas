import { useId, useState, type FormEvent } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Dropdown } from '@cratis/components/Dropdown';
import { Button, TextArea, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Panel } from '../../Design/Planning';
import { fillTemplate } from '../../Localization/fillTemplate';
import { EncounterNoteFormViewModel } from './EncounterNoteFormViewModel';
import type { EncounterPrepNoteRow } from './Listing/Listing';
import { RemoveEncounterPrepNote } from './Removing/Removing';
import { SaveEncounterPrepNote } from './Saving/Saving';
import { encounterPrepText } from './encounterPrepText';
import './EncounterPrep.css';

interface EditorProps {
    workspaceId: Guid;
    rows: readonly EncounterPrepNoteRow[];
    requestedNote?: string;
}

interface NoteFormProps { workspaceId: Guid; row?: EncounterPrepNoteRow; onRemoved: () => void }

const NoteForm = withViewModel<EncounterNoteFormViewModel, NoteFormProps>(EncounterNoteFormViewModel, ({ viewModel: form, props: { workspaceId, row, onRemoved } }) => {
    const text = useTranslation(encounterPrepText);
    const id = useId();
    const [instance, setInstance] = useState(row?.note.key.instance ?? '');
    const [boss, setBoss] = useState(row?.note.key.boss ?? '');
    const [build, setBuild] = useState(row?.note.key.build ?? '');
    const [body, setBody] = useState(row?.note.text ?? '');
    const [save, setSave] = SaveEncounterPrepNote.use();
    const [remove, setRemove] = RemoveEncounterPrepNote.use();
    const valid = !!(instance.trim() && boss.trim() && build.trim() && body.trim());
    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || form.busy) return;
        setSave({ workspaceId, note: { key: { instance, boss, build }, text: body } });
        await form.save(save);
    };
    const deleteNote = async () => {
        if (!row || form.busy) return;
        setRemove({ workspaceId, key: row.note.key });
        if (await form.remove(remove)) onRemoved();
    };
    return <form onSubmit={submit} className='encounter-notes__form'>
        <div className='encounter-notes__fields'>
            <div className='encounter-notes__field'>
                <label htmlFor={`${id}-instance`}>{text.instance}</label>
                <TextInput id={`${id}-instance`} required value={instance} disabled={form.busy || !!row} maxLength={96} onChange={setInstance} />
            </div>
            <div className='encounter-notes__field'>
                <label htmlFor={`${id}-boss`}>{text.boss}</label>
                <TextInput id={`${id}-boss`} required value={boss} disabled={form.busy || !!row} maxLength={96} onChange={setBoss} />
            </div>
            <div className='encounter-notes__field'>
                <label htmlFor={`${id}-build`}>{text.build}</label>
                <TextInput id={`${id}-build`} required value={build} disabled={form.busy || !!row} maxLength={40} onChange={setBuild} />
            </div>
        </div>
        <div className='encounter-notes__field'>
            <label htmlFor={`${id}-note`}>{text.note}</label>
            <TextArea id={`${id}-note`} required rows={3} value={body} disabled={form.busy} maxLength={1000} onChange={value => setBody(value.slice(0, 1000))} />
        </div>
        <div className='encounter-notes__actions'>
            <Button type='submit' disabled={form.busy || !valid}>{text.save}</Button>
            {row && <Button tone='critical' variant='ghost' disabled={form.busy} onClick={() => void deleteNote()}>{text.remove}</Button>}
        </div>
        {form.failed && <div role='alert'><Message severity='error' text={text.failed} live={false} /></div>}
        {form.saved && <p role='status' className='encounter-notes__text'>{text.saved}</p>}
    </form>;
});

export const EncounterNotesEditor = ({ workspaceId, rows, requestedNote }: EditorProps) => {
    const text = useTranslation(encounterPrepText);
    const selectId = useId();
    const [selected, setSelected] = useState(requestedNote ?? '');
    const [removed, setRemoved] = useState(false);
    const row = rows.find(entry => entry.id === selected);
    return <Panel title={text.title}>
        <div className='encounter-notes atlas-no-print'>
            <p className='encounter-notes__text encounter-notes__guidance'>{text.guidance}</p>
            <div className='encounter-notes__field'>
                <label id={`${selectId}-label`} htmlFor={selectId}>{text.savedNote}</label>
                <Dropdown<string | null> id={selectId} aria-labelledby={`${selectId}-label`} placeholder='' value={row?.id ?? ''}
                    onChange={value => {
                        if (value == null) return;
                        setRemoved(false);
                        setSelected(value);
                    }}
                    options={[{ value: '', label: text.newNote }, ...rows.map(({ id, note }) => ({ value: id, label: fillTemplate(text.entry, { ...note.key }) }))]} />
            </div>
            {selected && !row && <div role='alert'><Message severity='info' text={text.unavailable} live={false} /></div>}
            <NoteForm key={row?.id ?? 'new'} workspaceId={workspaceId} row={row} onRemoved={() => { setSelected(''); setRemoved(true); }} />
            {removed && <p role='status' className='encounter-notes__text'>{text.removed}</p>}
        </div>
    </Panel>;
};
