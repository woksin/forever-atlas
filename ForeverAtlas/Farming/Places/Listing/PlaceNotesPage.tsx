// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useSearchParams } from 'react-router-dom';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { attachmentFrom, attachmentType, placeNotesLink, sameAttachment } from '../attachmentLinks';
import type { PlaceAttachment } from '../PlaceAttachment';
import { placeNotesText } from '../placeNotesText';
import { RemovePlaceNoteButton } from '../Removing/RemovePlaceNoteButton';
import { PlaceNoteForm } from '../Saving/PlaceNoteForm';
import { PlaceNotesInWorkspace, type PlaceNoteRow } from './Listing';
import { PlaceNoteEntry } from './PlaceNoteEntry';
import '../placeNotes.css';

const groupsByZone = (rows: PlaceNoteRow[]) => {
    const groups = new Map<string, PlaceNoteRow[]>();
    for (const row of rows) {
        const key = row.details.zone.toLowerCase();
        const group = groups.get(key);
        if (group) group.push(row);
        else groups.set(key, [row]);
    }
    return [...groups.values()];
};

const WorkspacePlaceNotes = ({ workspaceId, attachment, note }: { workspaceId: Guid; attachment?: PlaceAttachment; note?: string }) => {
    const text = useTranslation(placeNotesText);
    const [result] = PlaceNotesInWorkspace.use({ workspaceId });
    const [adding, setAdding] = useState(false);
    const [editing, setEditing] = useState<string>();
    const data = result.data?.find(snapshot => snapshot.id.toString() === workspaceId.toString());
    const goals = data?.goals ?? [];
    const rows = (data?.notes ?? []).filter(row =>
        (!note || row.id.toString() === note) && (!attachment || sameAttachment(row.details.attachment, attachment)));
    const workspace = workspaceId.toString();
    const describe = (value: PlaceAttachment) => {
        const type = attachmentType(value.kind);
        if (type === 'goal') return `${text.goal}: ${goals.find(goal => goal.id.toString() === value.key)?.name ?? text.missingGoal}`;
        return `${type === 'item' ? text.itemId : type ? text[type] : text.attach}: ${value.key}`;
    };

    return (
        <QueryState {...result} hasData={result.hasData} isEmpty={!data} emptyMessage={text.noWorkspace}>
            {attachment && (
                <div className='place-notes__row place-notes__row--wrap'>
                    <h2 className='place-notes__section-title'>{describe(attachment)}</h2>
                    <AtlasLinkButton variant='ghost' to={placeNotesLink(workspace)}>{text.allNotes}</AtlasLinkButton>
                </div>
            )}
            {note && !attachment && <AtlasLinkButton variant='ghost' to={placeNotesLink(workspace)} className='place-notes__self-start'>{text.allNotes}</AtlasLinkButton>}
            {data && !note && (adding ? (
                <Surface className='place-notes__card'>
                    <PlaceNoteForm workspaceId={workspaceId} goals={goals} initialAttachment={attachment} onDone={() => setAdding(false)} />
                </Surface>
            ) : <Button variant='outline' className='place-notes__self-start' onClick={() => { setEditing(undefined); setAdding(true); }}>{text.add}</Button>)}
            {data && rows.length === 0 && <p role='status' className='place-notes__plain'>{note ? text.notFound : text.empty}</p>}
            {groupsByZone(rows).map(group => (
                <section className='place-notes__stack place-notes__stack--tight' key={group[0]!.details.zone.toLowerCase()}>
                    {attachment
                        ? <h3 className='place-notes__section-title'>{group[0]!.details.zone}</h3>
                        : <h2 className='place-notes__section-title'>{group[0]!.details.zone}</h2>}
                    {group.map(row => {
                        const linked = row.details.attachment;
                        const id = row.id.toString();
                        return (
                            <Surface key={id} className='place-notes__card'>
                                {editing === id ? <PlaceNoteForm workspaceId={workspaceId} goals={goals} row={row} onDone={() => setEditing(undefined)} /> : (
                                    <div className='place-notes__stack place-notes__stack--tight'>
                                        <PlaceNoteEntry key={`${id}:${row.savedAt}`} row={row} />
                                        {linked && !attachment && <AtlasLinkButton size='small' variant='ghost' to={placeNotesLink(workspace, linked)}
                                            className='place-notes__self-start place-notes__linked'>{describe(linked)}</AtlasLinkButton>}
                                        <div className='place-notes__row place-notes__row--top'>
                                            <Button size='small' variant='ghost' onClick={() => { setAdding(false); setEditing(id); }}>{text.edit}</Button>
                                            <RemovePlaceNoteButton workspaceId={workspaceId} row={row} />
                                        </div>
                                    </div>
                                )}
                            </Surface>
                        );
                    })}
                </section>
            ))}
        </QueryState>
    );
};

export const PlaceNotesPage = () => {
    const text = useTranslation(placeNotesText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const [params] = useSearchParams();
    const attachment = attachmentFrom(params);
    const note = params.get('note') ?? undefined;
    const workspace = selected?.id.toString();

    return (
        <section className='place-notes__page'>
            <div><AtlasLinkButton variant='ghost' to={workspace ? `/farming?workspace=${encodeURIComponent(workspace)}` : '/farming'}>{text.back}</AtlasLinkButton></div>
            <h1 className='place-notes__title'>{text.title}</h1>
            <p className='place-notes__plain'>{text.intro}</p>
            <QueryState isReady isPerforming={isLoading} hasData={!!selected} isAuthorized isSuccess={!isFailed}>
                {selected ? <WorkspacePlaceNotes key={`${workspace}:${attachment?.kind}:${attachment?.key}:${note}`} workspaceId={selected.id} attachment={attachment} note={note} />
                    : <p role='status' className='place-notes__plain'>{text.noWorkspace}</p>}
            </QueryState>
        </section>
    );
};
