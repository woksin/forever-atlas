// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type FormEvent } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, MenuItem, Stack, TextField } from '@mui/material';
import { SessionsInWorkspace } from '../../../Farming/Sessions/Journal/Journal';
import type { CharacterDirectoryEntry } from '../../Roster/Directory/Directory';
import { AddJournalNote } from '../Adding/Adding';
import { journalText } from '../journalText';
import { useJournalCommand } from '../useJournalCommand';
import type { JournalNote } from '../Listing/Listing';
import { EditJournalNote } from './Editing';

interface Props {
    workspaceId: Guid;
    roster: readonly CharacterDirectoryEntry[];
    initialCharacter?: string;
    note?: JournalNote;
    onDone: () => void;
}

export const JournalNoteForm = ({ workspaceId, roster, initialCharacter, note, onDone }: Props) => {
    const text = useTranslation(journalText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [add] = AddJournalNote.use();
    const [edit] = EditJournalNote.use();
    const [id] = useState(() => note?.id ?? Guid.parse(crypto.randomUUID()));
    const [character, setCharacter] = useState(note?.characterId.toString() ?? initialCharacter ?? '');
    const [body, setBody] = useState(note?.details.text ?? '');
    const [tags, setTags] = useState(note?.details.tags.join(', ') ?? '');
    const [activity, setActivity] = useState(note?.details.activity ?? '');
    const [session, setSession] = useState(note?.details.sessionId?.toString() ?? '');
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const runner = useJournalCommand();
    const options = sessions.data.filter(row => row.workspaceId.toString() === workspaceId.toString() && !row.isSample && row.characterId?.toString() === character);
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });
    const tagList = tags.split(',').map(tag => tag.trim()).filter(Boolean);
    const validTags = tagList.length <= 10 && tagList.every(tag => tag.length <= 32 && !/\p{Cc}/u.test(tag));
    const valid = !!character && !!body.trim() && body.length <= 4000 && validTags && activity.length <= 120 && !/\p{Cc}/u.test(activity);

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || runner.busy) return;
        const details = { text: body, tags: tagList, activity: activity.trim() || undefined, sessionId: session ? Guid.parse(session) : undefined };
        const saved = await runner.run(() => {
            if (note) {
                edit.workspaceId = workspaceId;
                edit.noteId = id;
                edit.details = details;
                return edit.execute();
            }
            add.workspaceId = workspaceId;
            add.noteId = id;
            add.characterId = Guid.parse(character);
            add.details = details;
            return add.execute();
        });
        if (saved) onDone();
    };

    return (
        <Box component='form' onSubmit={event => void save(event)}>
            <Stack spacing={1.5}>
                {!note && <TextField select size='small' required label={text.character} value={character}
                    onChange={event => { setCharacter(event.target.value); setSession(''); }}>
                    <MenuItem value='' disabled>{text.character}</MenuItem>
                    {roster.map(row => <MenuItem key={row.id.toString()} value={row.id.toString()}>{row.name}</MenuItem>)}
                </TextField>}
                <TextField size='small' required multiline minRows={3} label={text.note} value={body} helperText={text.noteHint}
                    onChange={event => setBody(event.target.value)} slotProps={{ htmlInput: { maxLength: 4000 } }} />
                <TextField size='small' label={text.tags} value={tags} error={!validTags} helperText={text.tagsHint}
                    onChange={event => setTags(event.target.value)} slotProps={{ htmlInput: { maxLength: 338 } }} />
                <TextField size='small' label={text.activity} value={activity}
                    onChange={event => setActivity(event.target.value)} slotProps={{ htmlInput: { maxLength: 120 } }} />
                <TextField select size='small' disabled={!character} label={text.session} value={session} onChange={event => setSession(event.target.value)}>
                    <MenuItem value=''>{text.noSession}</MenuItem>
                    {session && !options.some(row => row.id.toString() === session) && <MenuItem value={session}>{text.sessionUnavailable}</MenuItem>}
                    {options.map(row => <MenuItem key={row.id.toString()} value={row.id.toString()}>{[date.format(new Date(row.startedAt)), row.routeName].filter(Boolean).join(' · ')}</MenuItem>)}
                </TextField>
                {runner.errors.map((error, index) => <Alert key={index} severity='error'>{error}</Alert>)}
                <Stack direction='row' spacing={1}>
                    <Button type='submit' variant='contained' disabled={!valid || runner.busy}>{text.save}</Button>
                    <Button onClick={onDone} disabled={runner.busy}>{text.cancel}</Button>
                </Stack>
            </Stack>
        </Box>
    );
};
