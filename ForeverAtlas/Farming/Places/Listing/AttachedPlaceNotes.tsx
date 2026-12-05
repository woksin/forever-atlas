// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button, Stack, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Link } from 'react-router-dom';
import { QueryState } from '../../../Design/QueryState';
import { placeNotesLink, sameAttachment } from '../attachmentLinks';
import type { PlaceAttachment } from '../PlaceAttachment';
import { placeNotesText } from '../placeNotesText';
import { PlaceNoteEntry } from './PlaceNoteEntry';
import { PlaceNotesInWorkspace } from './Listing';

export const AttachedPlaceNotes = ({ workspaceId, attachment, onOpen }: { workspaceId: Guid; attachment: PlaceAttachment; onOpen: () => void }) => {
    const text = useTranslation(placeNotesText);
    const [result] = PlaceNotesInWorkspace.use({ workspaceId });
    const notes = result.data?.find(snapshot => snapshot.id.toString() === workspaceId.toString())?.notes.filter(row => sameAttachment(row.details.attachment, attachment)) ?? [];
    return (
        <Stack component='section' spacing={1} sx={{ borderTop: 1, borderColor: 'divider', pt: 1 }}>
            <Typography variant='subtitle2' component='h4'>{text.title}</Typography>
            <QueryState {...result} isEmpty={result.hasData && notes.length === 0} emptyMessage={text.empty}>
                {notes.map(row => <PlaceNoteEntry key={`${row.id}:${row.savedAt}`} row={row} showZone />)}
            </QueryState>
            <Button size='small' component={Link} to={placeNotesLink(workspaceId.toString(), attachment)} onClick={onOpen} sx={{ alignSelf: 'flex-start' }}>
                {notes.length > 0 ? text.title : text.add}
            </Button>
        </Stack>
    );
};
