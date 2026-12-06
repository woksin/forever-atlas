// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, Paper, Stack, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { journalText } from '../journalText';
import { journalLink, latestPinned, useJournalNotes } from './journalView';
import type { JournalNote } from './Listing';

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
        <Stack component={Paper} variant='outlined' spacing={1} sx={{ p: 2 }}>
            <Typography variant='h6' component='h2'>{note ? text.privatePinned : text.title}</Typography>
            {name && <Typography color='text.secondary'>{name}</Typography>}
            {note && <Typography sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', display: '-webkit-box', WebkitBoxOrient: 'vertical', WebkitLineClamp: 4, overflow: 'hidden' }}>
                {note.details.text}
            </Typography>}
            {recap && <Typography variant='body2' color='text.secondary'>{text.privateOnly}</Typography>}
            <Button size='small' component={Link} to={journalLink(workspaceId, owner ?? characterId)} sx={{ alignSelf: 'flex-start' }}>{text.open}</Button>
        </Stack>
    );
};
