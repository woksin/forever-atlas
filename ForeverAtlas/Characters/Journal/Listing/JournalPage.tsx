// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button as ActionButton, TextInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../../Roster/Directory/Directory';
import { JournalNoteForm } from '../Editing/JournalNoteForm';
import { journalText } from '../journalText';
import { JournalNoteCard } from './JournalNoteCard';
import { journalLink, newestFirst, useJournalNotes } from './journalView';
import type { JournalNote } from './Listing';
import '../journal.css';

const Journal = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: string }) => {
    const text = useTranslation(journalText);
    const { result, book } = useJournalNotes(workspaceId);
    const [characters] = CharactersInWorkspace.use({ workspaceId });
    const [search, setSearch] = useState('');
    const searchId = useId();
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
        <QueryState {...result} hasData={result.hasData}>
            <div className='journal-page'>
                <div className='journal-page__row'>
                    <AtlasLinkButton to={returnTo} variant='ghost'>{text.back}</AtlasLinkButton>
                    {!editor && <ActionButton disabled={!active.length} onClick={() => setEditor('new')} label={text.add} />}
                </div>
                {editor ? <JournalNoteForm workspaceId={workspaceId} roster={active}
                    initialCharacter={active.find(row => row.id.toString() === characterId)?.id.toString()}
                    note={editor === 'new' ? undefined : editor} onDone={() => setEditor(undefined)} /> : <>
                    <div className='journal-form__field'>
                        <label id={`${searchId}-character-label`} htmlFor={`${searchId}-character`}>{text.character}</label>
                        <Dropdown<string | null> id={`${searchId}-character`} aria-labelledby={`${searchId}-character-label`} placeholder='' value={characterId}
                            onChange={value => { if (value != null) navigate(journalLink(workspaceId, value)); }}
                            options={[{ value: '', label: text.all },
                                ...(characterId && !names.has(characterId) ? [{ value: characterId, label: text.unknownCharacter }] : []),
                                ...roster.map(row => ({ value: row.id.toString(), label: row.name.toString() }))]} />
                    </div>
                    <div className='journal-form__field'>
                        <label htmlFor={searchId}>{text.search}</label>
                        <TextInput id={searchId} value={search} onChange={setSearch} />
                    </div>
                    {visible.length === 0 && <p role='status' className='journal-page__text journal-page__text--secondary'>{filtered.length ? text.noMatches : text.empty}</p>}
                    {visible.map(note => <JournalNoteCard key={note.id.toString()} workspaceId={workspaceId} note={note}
                        character={names.get(note.characterId.toString()) ?? text.unknownCharacter}
                        canEdit={names.has(note.characterId.toString())} onEdit={() => setEditor(note)} />)}
                </>}
            </div>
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
        <section className='journal-page'>
            <h1 className='journal-page__title'>{text.title}</h1>
            <p className='journal-page__text journal-page__text--secondary'>{text.intro}</p>
            {workspace ? <Journal key={`${workspace.id}:${characterId}`} workspaceId={workspace.id} characterId={characterId} />
                : <p className='journal-page__text journal-page__text--secondary'>{isLoading ? text.loading : text.noWorkspace}</p>}
        </section>
    );
};
