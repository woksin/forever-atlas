// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Button, Chip, Paper, Stack, Typography } from '@mui/material';
import { DeleteJournalNote } from '../Deleting/Deleting';
import { journalText } from '../journalText';
import { useJournalCommand } from '../useJournalCommand';
import { PinJournalNote } from '../Pinning/Pinning';
import type { JournalNote } from './Listing';

interface Props {
    workspaceId: Guid;
    note: JournalNote;
    character: string;
    canEdit: boolean;
    onEdit: () => void;
}

export const JournalNoteCard = ({ workspaceId, note, character, canEdit, onEdit }: Props) => {
    const text = useTranslation(journalText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });
    const [confirm, setConfirm] = useState(false);
    const [pin] = PinJournalNote.use();
    const [remove] = DeleteJournalNote.use();
    const runner = useJournalCommand();
    const togglePin = () => runner.run(() => {
        pin.workspaceId = workspaceId;
        pin.noteId = note.id;
        pin.pinned = !note.pinnedAt;
        return pin.execute();
    });
    const deleteNote = () => runner.run(() => {
        remove.workspaceId = workspaceId;
        remove.noteId = note.id;
        return remove.execute();
    });
    return (
        <Stack component={Paper} variant='outlined' spacing={1} sx={{ p: 2, minWidth: 0 }}>
            <Stack direction='row' spacing={1} alignItems='center' useFlexGap sx={{ flexWrap: 'wrap' }}>
                <Typography variant='subtitle1' component='h3'>{character}</Typography>
                {note.pinnedAt && <Chip size='small' label={text.pinned} />}
            </Stack>
            <Typography variant='body2' color='text.secondary'>
                {date.format(new Date(note.createdAt))}{note.editedAt && ` · ${text.edited}: ${date.format(new Date(note.editedAt))}`}
            </Typography>
            <Typography sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{note.details.text}</Typography>
            {note.details.activity && <Typography color='text.secondary' sx={{ overflowWrap: 'anywhere' }}>{note.details.activity}</Typography>}
            {note.details.sessionId && <Typography variant='body2' color='text.secondary'>{text.attachedSession}</Typography>}
            {!!note.details.tags.length && <Stack direction='row' spacing={0.5} useFlexGap sx={{ flexWrap: 'wrap' }}>
                {note.details.tags.map(tag => <Chip key={tag} size='small' label={tag} />)}
            </Stack>}
            {runner.errors.map((error, index) => <Alert key={index} severity='error'>{error}</Alert>)}
            {confirm && <Alert severity='warning'>{text.confirmDelete}</Alert>}
            <Stack direction='row' spacing={1}>
                {confirm ? <>
                    <Button size='small' color='error' disabled={runner.busy} onClick={() => void deleteNote()}>{text.delete}</Button>
                    <Button size='small' disabled={runner.busy} onClick={() => setConfirm(false)}>{text.cancel}</Button>
                </> : <>
                    {canEdit && <Button size='small' disabled={runner.busy} onClick={onEdit}>{text.edit}</Button>}
                    <Button size='small' disabled={runner.busy} onClick={() => void togglePin()}>{note.pinnedAt ? text.unpin : text.pin}</Button>
                    <Button size='small' color='error' disabled={runner.busy} onClick={() => setConfirm(true)}>{text.delete}</Button>
                </>}
            </Stack>
        </Stack>
    );
};
