import { useState, type FormEvent } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { Panel } from '../../Design/Planning';
import { fillTemplate } from '../../Localization/fillTemplate';
import type { EncounterPrepNoteRow } from './Listing/Listing';
import { RemoveEncounterPrepNote } from './Removing/Removing';
import { SaveEncounterPrepNote } from './Saving/Saving';
import { encounterPrepText } from './encounterPrepText';

interface EditorProps {
    workspaceId: Guid;
    rows: readonly EncounterPrepNoteRow[];
    requestedNote?: string;
}

const NoteForm = ({ workspaceId, row, onRemoved }: { workspaceId: Guid; row?: EncounterPrepNoteRow; onRemoved: () => void }) => {
    const text = useTranslation(encounterPrepText);
    const [instance, setInstance] = useState(row?.note.key.instance ?? '');
    const [boss, setBoss] = useState(row?.note.key.boss ?? '');
    const [build, setBuild] = useState(row?.note.key.build ?? '');
    const [body, setBody] = useState(row?.note.text ?? '');
    const [save, setSave] = SaveEncounterPrepNote.use();
    const [remove, setRemove] = RemoveEncounterPrepNote.use();
    const [status, setStatus] = useState('');
    const runner = useCommandRunner(text.failed);
    const valid = !!(instance.trim() && boss.trim() && build.trim() && body.trim());
    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || runner.busy) return;
        setStatus('');
        setSave({ workspaceId, note: { key: { instance, boss, build }, text: body } });
        if (await runner.run(() => save.execute())) setStatus(text.saved);
    };
    const deleteNote = async () => {
        if (!row || runner.busy) return;
        setStatus('');
        setRemove({ workspaceId, key: row.note.key });
        if (await runner.run(() => remove.execute())) onRemoved();
    };
    return <Stack component='form' onSubmit={submit} spacing={1.5}>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.5}>
            <TextField fullWidth required size='small' label={text.instance} value={instance} disabled={runner.busy || !!row}
                onChange={event => setInstance(event.target.value)} slotProps={{ htmlInput: { maxLength: 96 } }} />
            <TextField fullWidth required size='small' label={text.boss} value={boss} disabled={runner.busy || !!row}
                onChange={event => setBoss(event.target.value)} slotProps={{ htmlInput: { maxLength: 96 } }} />
            <TextField fullWidth required size='small' label={text.build} value={build} disabled={runner.busy || !!row}
                onChange={event => setBuild(event.target.value)} slotProps={{ htmlInput: { maxLength: 40 } }} />
        </Stack>
        <TextField required size='small' multiline minRows={3} label={text.note} value={body} disabled={runner.busy}
            onChange={event => setBody(event.target.value.slice(0, 1000))} slotProps={{ htmlInput: { maxLength: 1000 } }} />
        <Stack direction='row' spacing={1}>
            <Button type='submit' variant='contained' disabled={runner.busy || !valid}>{text.save}</Button>
            {row && <Button color='error' disabled={runner.busy} onClick={() => void deleteNote()}>{text.remove}</Button>}
        </Stack>
        {runner.errors.length > 0 && <Alert severity='error'>{text.failed}</Alert>}
        {status && <Typography role='status'>{status}</Typography>}
    </Stack>;
};

export const EncounterNotesEditor = ({ workspaceId, rows, requestedNote }: EditorProps) => {
    const text = useTranslation(encounterPrepText);
    const [selected, setSelected] = useState(requestedNote ?? '');
    const [removed, setRemoved] = useState(false);
    const row = rows.find(entry => entry.id === selected);
    return <Panel title={text.title}>
        <Stack spacing={1.5} className='atlas-no-print'>
            <Typography variant='body2' color='text.secondary'>{text.guidance}</Typography>
            <TextField select size='small' label={text.savedNote} value={row?.id ?? ''} onChange={event => {
                setRemoved(false);
                setSelected(event.target.value);
            }}>
                <MenuItem value=''>{text.newNote}</MenuItem>
                {rows.map(({ id, note }) => <MenuItem key={id} value={id}>{fillTemplate(text.entry, { ...note.key })}</MenuItem>)}
            </TextField>
            {selected && !row && <Alert severity='info'>{text.unavailable}</Alert>}
            <NoteForm key={row?.id ?? 'new'} workspaceId={workspaceId} row={row} onRemoved={() => { setSelected(''); setRemoved(true); }} />
            {removed && <Typography role='status'>{text.removed}</Typography>}
        </Stack>
    </Panel>;
};
