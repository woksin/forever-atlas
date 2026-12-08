// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { QueryState } from '../../../Design/QueryState';
import { placeNotesLink, sameAttachment } from '../attachmentLinks';
import type { PlaceAttachment } from '../PlaceAttachment';
import { placeNotesText } from '../placeNotesText';
import { PlaceNoteEntry } from './PlaceNoteEntry';
import { PlaceNotesInWorkspace } from './Listing';
import '../placeNotes.css';

export const AttachedPlaceNotes = ({ workspaceId, attachment, onOpen }: { workspaceId: Guid; attachment: PlaceAttachment; onOpen: () => void }) => {
    const text = useTranslation(placeNotesText);
    const [result] = PlaceNotesInWorkspace.use({ workspaceId });
    const notes = result.data?.find(snapshot => snapshot.id.toString() === workspaceId.toString())?.notes.filter(row => sameAttachment(row.details.attachment, attachment)) ?? [];
    return (
        <section className='place-notes__attached'>
            <h4 className='place-notes__zone'>{text.title}</h4>
            <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && notes.length === 0} emptyMessage={text.empty}>
                {notes.map(row => <PlaceNoteEntry key={`${row.id}:${row.savedAt}`} row={row} showZone />)}
            </QueryState>
            <AtlasLinkButton size='small' variant='ghost' to={placeNotesLink(workspaceId.toString(), attachment)} onClick={onOpen} className='place-notes__self-start'>
                {notes.length > 0 ? text.title : text.add}
            </AtlasLinkButton>
        </section>
    );
};
