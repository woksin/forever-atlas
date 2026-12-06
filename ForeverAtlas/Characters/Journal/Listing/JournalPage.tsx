// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../../Roster/Directory/Directory';
import { JournalNoteForm } from '../Editing/JournalNoteForm';
import { journalText } from '../journalText';
import { JournalNoteCard } from './JournalNoteCard';
import { journalLink, newestFirst, useJournalNotes } from './journalView';
import type { JournalNote } from './Listing';

const Journal = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: string }) => {
    const text = useTranslation(journalText);
    const { result, book } = useJournalNotes(workspaceId);
    const [characters] = CharactersInWorkspace.use({ workspaceId });
    const [search, setSearch] = useState('');
    const navigate = useNavigate();
    const [editor, setEditor] = useState<JournalNote | 'new'>();
    const roster = characters.data.filter(row => row.workspaceId.toString() === workspaceId.toString());
    const active = roster.filter(row => !row.retiredAt);
    const names = new Map(roster.map(row => [row.id.toString(), row.name.toString()]));
    const filtered = (book?.notes ?? []).filter(note => !characterId || note.characterId.toString() === characterId);
    const words = search.toLocaleLowerCase().trim().split(/\s+/).filter(Boolean);
    const visible = filtered.filter(note => {
        const { details } = note;
        const searchable = [details.text, details.activity, ...details.tags, names.get(note.characterId.toString())].join(' ').toLocaleLowerCase();
        return words.every(word => searchable.includes(word));
    }).sort(newestFirst);
    const returnTo = `/characters${characterId ? `/${encodeURIComponent(characterId)}` : ''}?workspace=${workspaceId}`;

    return (
        <QueryState {...result}>
            <Stack spacing={2}>
                <Stack direction='row' spacing={1}>
                    <Button component={Link} to={returnTo}>{text.back}</Button>
                    {!editor && <Button variant='contained' disabled={!active.length} onClick={() => setEditor('new')}>{text.add}</Button>}
                </Stack>
                {editor ? <JournalNoteForm workspaceId={workspaceId} roster={active}
                    initialCharacter={active.find(row => row.id.toString() === characterId)?.id.toString()}
                    note={editor === 'new' ? undefined : editor} onDone={() => setEditor(undefined)} /> : <>
                    <TextField select size='small' label={text.character} value={characterId}
                        onChange={event => navigate(journalLink(workspaceId, event.target.value))}>
                        <MenuItem value=''>{text.all}</MenuItem>
                        {characterId && !names.has(characterId) && <MenuItem value={characterId}>{text.unknownCharacter}</MenuItem>}
                        {roster.map(row => <MenuItem key={row.id.toString()} value={row.id.toString()}>{row.name}</MenuItem>)}
                    </TextField>
                    <TextField size='small' label={text.search} value={search} onChange={event => setSearch(event.target.value)} />
                    {visible.length === 0 && <Typography role='status' color='text.secondary'>{filtered.length ? text.noMatches : text.empty}</Typography>}
                    {visible.map(note => <JournalNoteCard key={note.id.toString()} workspaceId={workspaceId} note={note}
                        character={names.get(note.characterId.toString()) ?? text.unknownCharacter}
                        canEdit={names.has(note.characterId.toString())} onEdit={() => setEditor(note)} />)}
                </>}
            </Stack>
        </QueryState>
    );
};

export const JournalPage = () => {
    const text = useTranslation(journalText);
    const { selected, isLoading } = useSelectedWorkspace();
    const [params] = useSearchParams();
    const explicitWorkspace = params.get('workspace');
    const workspace = !explicitWorkspace || selected?.id.toString() === explicitWorkspace ? selected : undefined;
    const characterId = params.get('character') ?? '';
    return (
        <Stack component='section' spacing={2}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {workspace ? <Journal key={`${workspace.id}:${characterId}`} workspaceId={workspace.id} characterId={characterId} />
                : <Typography color='text.secondary'>{isLoading ? text.loading : text.noWorkspace}</Typography>}
        </Stack>
    );
};
