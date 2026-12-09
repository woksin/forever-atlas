// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { journalText } from '../journalText';
import { journalLink, latestPinned, useJournalNotes } from './journalView';
import type { JournalNote } from './Listing';
import '../journal.css';

interface Props {
    workspaceId: Guid;
    characterId?: string;
    characterName?: (id: string) => string | undefined;
    recap?: boolean;
}

/** Local preview only: never added to recap blocks or any egress shape. */
export const PinnedJournalNote = (props: Props) => {
    const { book } = useJournalNotes(props.workspaceId);
    const note = latestPinned(book?.notes, props.characterId);
    return props.recap && !note ? null : <PinnedJournalNotePreview {...props} note={note} />;
};

export const PinnedJournalNotePreview = ({ workspaceId, characterId, characterName, recap, note }: Props & { note?: JournalNote }) => {
    const text = useTranslation(journalText);
    const owner = note?.characterId.toString();
    const name = owner && characterName?.(owner);
    return (
        <Surface className='journal-note'>
            <h2 className='journal-note__heading'>{note ? text.privatePinned : text.title}</h2>
            {name && <p className='journal-page__text journal-page__text--secondary'>{name}</p>}
            {note && <p className='journal-note__body journal-note__clamp'>
                {note.details.text}
            </p>}
            {recap && <p className='journal-page__text journal-page__text--secondary'>{text.privateOnly}</p>}
            <AtlasLinkButton size='small' to={journalLink(workspaceId, owner ?? characterId)} variant='ghost' style={{ alignSelf: 'flex-start' }}>{text.open}</AtlasLinkButton>
        </Surface>
    );
};
