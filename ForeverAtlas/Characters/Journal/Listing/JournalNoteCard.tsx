// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { DeleteJournalNote } from '../Deleting/Deleting';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { journalText } from '../journalText';
import { PinJournalNote } from '../Pinning/Pinning';
import type { JournalNote } from './Listing';
import { JournalNoteCardViewModel } from './JournalNoteCardViewModel';
import '../journal.css';

interface Props {
    workspaceId: Guid;
    note: JournalNote;
    character: string;
    canEdit: boolean;
    onEdit: () => void;
}

export const JournalNoteCard = withViewModel<JournalNoteCardViewModel, Props>(JournalNoteCardViewModel, ({ viewModel: card, props: { workspaceId, note, character, canEdit, onEdit } }) => {
    const text = useTranslation(journalText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' });
    const [pin] = PinJournalNote.use();
    const [remove] = DeleteJournalNote.use();
    const messages = { failed: text.failed, invalid: text.invalid, refusals: text.refusals };
    return (
        <Surface className='journal-note'>
            <div className='journal-page__row'>
                <h3 className='journal-note__name'>{character}</h3>
                {note.pinnedAt && <Tag value={text.pinned} />}
            </div>
            <p className='journal-page__text journal-page__text--secondary'>
                {note.inGame
                    ? fillTemplate(text.notedInGame, { at: date.format(new Date(note.inGame.notedAt)) }) + (note.inGame.zone ? ` · ${note.inGame.zone}` : '')
                    : date.format(new Date(note.createdAt))}{note.editedAt && ` · ${text.edited}: ${date.format(new Date(note.editedAt))}`}
            </p>
            <p className='journal-note__body'>{note.details.text}</p>
            {note.details.activity && <p className='journal-page__text journal-page__text--secondary journal-page__text--wrap'>{note.details.activity}</p>}
            {note.details.sessionId && <p className='journal-page__text journal-page__text--secondary'>{text.attachedSession}</p>}
            {!!note.details.tags.length && <div className='journal-note__tags'>
                {note.details.tags.map(tag => <Tag key={tag} value={tag} />)}
            </div>}
            {card.errors.map((error, index) => <Message key={index} severity='error' text={error} />)}
            {card.confirming && <div role='alert'><Message severity='warn' text={text.confirmDelete} live={false} /></div>}
            <div className='journal-note__actions'>
                {card.confirming ? <>
                    <Button size='small' variant='ghost' tone='critical' disabled={card.busy} onClick={() => void card.remove(remove, workspaceId, note, messages)} label={text.delete} />
                    <Button size='small' variant='ghost' disabled={card.busy} onClick={() => card.confirmDelete(false)} label={text.cancel} />
                </> : <>
                    {canEdit && <Button size='small' variant='ghost' disabled={card.busy} onClick={onEdit} label={text.edit} />}
                    <Button size='small' variant='ghost' disabled={card.busy} onClick={() => void card.togglePin(pin, workspaceId, note, messages)} label={note.pinnedAt ? text.unpin : text.pin} />
                    <Button size='small' variant='ghost' tone='critical' disabled={card.busy} onClick={() => card.confirmDelete(true)} label={text.delete} />
                </>}
            </div>
        </Surface>
    );
});
