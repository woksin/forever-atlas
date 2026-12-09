// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type FormEvent } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, TextArea, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { SessionsInWorkspace } from '../../../Farming/Sessions/Journal/Journal';
import type { CharacterDirectoryEntry } from '../../Roster/Directory/Directory';
import { AddJournalNote } from '../Adding/Adding';
import { journalText } from '../journalText';
import type { JournalNote } from '../Listing/Listing';
import { EditJournalNote } from './Editing';
import { JournalNoteFormViewModel } from './JournalNoteFormViewModel';
import '../journal.css';

interface Props {
    workspaceId: Guid;
    roster: readonly CharacterDirectoryEntry[];
    initialCharacter?: string;
    note?: JournalNote;
    onDone: () => void;
}

export const JournalNoteForm = withViewModel<JournalNoteFormViewModel, Props>(JournalNoteFormViewModel, ({ viewModel: form, props: { workspaceId, roster, initialCharacter, note, onDone } }) => {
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
    const ids = useId();
    const options = sessions.data.filter(row => row.workspaceId.toString() === workspaceId.toString() && !row.isSample && row.characterId?.toString() === character);
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });
    const tagList = tags.split(',').map(tag => tag.trim()).filter(Boolean);
    const validTags = tagList.length <= 10 && tagList.every(tag => tag.length <= 32 && !/\p{Cc}/u.test(tag));
    const valid = !!character && !!body.trim() && body.length <= 4000 && validTags && activity.length <= 120 && !/\p{Cc}/u.test(activity);

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || form.busy) return;
        const details = { text: body, tags: tagList, activity: activity.trim() || undefined, sessionId: session ? Guid.parse(session) : undefined };
        const saved = await form.save({
            workspaceId, noteId: id, characterId: note ? undefined : Guid.parse(character), details, editing: !!note,
            messages: { failed: text.failed, invalid: text.invalid, refusals: text.refusals },
        }, add, edit);
        if (saved) onDone();
    };

    const hint = (id: string, content: string) => <p id={id} className='journal-form__hint'>{content}</p>;

    return (
        <form className='journal-form' onSubmit={event => void save(event)}>
            {!note && <div className='journal-form__field'>
                <label id={`${ids}-character-label`} htmlFor={`${ids}-character`}>{text.character}</label>
                <Dropdown<string | null> id={`${ids}-character`} aria-labelledby={`${ids}-character-label`} placeholder='' value={character}
                    onChange={value => { if (value != null) { setCharacter(value); setSession(''); } }}
                    options={roster.map(row => ({ value: row.id.toString(), label: row.name.toString() }))} />
            </div>}
            <div className='journal-form__field'>
                <label htmlFor={`${ids}-note`}>{text.note}</label>
                <TextArea id={`${ids}-note`} required rows={3} value={body} aria-describedby={`${ids}-note-hint`}
                    onChange={setBody} maxLength={4000} />
                {hint(`${ids}-note-hint`, text.noteHint)}
            </div>
            <div className='journal-form__field'>
                <label htmlFor={`${ids}-tags`}>{text.tags}</label>
                <TextInput id={`${ids}-tags`} value={tags} invalid={!validTags} aria-describedby={`${ids}-tags-hint`}
                    onChange={setTags} maxLength={338} />
                {hint(`${ids}-tags-hint`, text.tagsHint)}
            </div>
            <div className='journal-form__field'>
                <label htmlFor={`${ids}-activity`}>{text.activity}</label>
                <TextInput id={`${ids}-activity`} value={activity} onChange={setActivity} maxLength={120} />
            </div>
            <div className='journal-form__field'>
                <label id={`${ids}-session-label`} htmlFor={`${ids}-session`}>{text.session}</label>
                <Dropdown<string | null> id={`${ids}-session`} aria-labelledby={`${ids}-session-label`} placeholder='' disabled={!character} value={session}
                    onChange={value => { if (value != null) setSession(value); }}
                    options={[{ value: '', label: text.noSession },
                        ...(session && !options.some(row => row.id.toString() === session) ? [{ value: session, label: text.sessionUnavailable }] : []),
                        ...options.map(row => ({ value: row.id.toString(), label: [date.format(new Date(row.startedAt)), row.routeName].filter(Boolean).join(' · ') }))]} />
            </div>
            {form.errors.map((error, index) => <Message key={index} severity='error' text={error} />)}
            <div className='journal-form__actions'>
                <Button type='submit' disabled={!valid || form.busy} label={text.save} />
                <Button variant='ghost' onClick={onDone} disabled={form.busy} label={text.cancel} />
            </div>
        </form>
    );
});
