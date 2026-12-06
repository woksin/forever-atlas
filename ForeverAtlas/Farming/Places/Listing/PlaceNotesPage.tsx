// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Button, Paper, Stack, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Link, useSearchParams } from 'react-router-dom';
import { QueryState } from '../../../Design/QueryState';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { attachmentFrom, attachmentType, placeNotesLink, sameAttachment } from '../attachmentLinks';
import type { PlaceAttachment } from '../PlaceAttachment';
import { placeNotesText } from '../placeNotesText';
import { RemovePlaceNoteButton } from '../Removing/RemovePlaceNoteButton';
import { PlaceNoteForm } from '../Saving/PlaceNoteForm';
import { PlaceNotesInWorkspace, type PlaceNoteRow } from './Listing';
import { PlaceNoteEntry } from './PlaceNoteEntry';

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
        <QueryState {...result} isEmpty={!data} emptyMessage={text.noWorkspace}>
            {attachment && (
                <Stack direction='row' spacing={1} flexWrap='wrap' alignItems='center'>
                    <Typography component='h2' variant='h6' sx={{ overflowWrap: 'anywhere' }}>{describe(attachment)}</Typography>
                    <Button component={Link} to={placeNotesLink(workspace)}>{text.allNotes}</Button>
                </Stack>
            )}
            {note && !attachment && <Button component={Link} to={placeNotesLink(workspace)} sx={{ alignSelf: 'flex-start' }}>{text.allNotes}</Button>}
            {data && !note && (adding ? (
                <Paper variant='outlined' sx={{ p: 2 }}>
                    <PlaceNoteForm workspaceId={workspaceId} goals={goals} initialAttachment={attachment} onDone={() => setAdding(false)} />
                </Paper>
            ) : <Button variant='outlined' sx={{ alignSelf: 'flex-start' }} onClick={() => { setEditing(undefined); setAdding(true); }}>{text.add}</Button>)}
            {data && rows.length === 0 && <Typography role='status'>{note ? text.notFound : text.empty}</Typography>}
            {groupsByZone(rows).map(group => (
                <Stack component='section' spacing={1} key={group[0]!.details.zone.toLowerCase()}>
                    <Typography variant='h6' component={attachment ? 'h3' : 'h2'} sx={{ overflowWrap: 'anywhere' }}>{group[0]!.details.zone}</Typography>
                    {group.map(row => {
                        const linked = row.details.attachment;
                        const id = row.id.toString();
                        return (
                            <Paper key={id} variant='outlined' sx={{ p: 2 }}>
                                {editing === id ? <PlaceNoteForm workspaceId={workspaceId} goals={goals} row={row} onDone={() => setEditing(undefined)} /> : (
                                    <Stack spacing={1}>
                                        <PlaceNoteEntry key={`${id}:${row.savedAt}`} row={row} />
                                        {linked && !attachment && <Button size='small' component={Link} to={placeNotesLink(workspace, linked)}
                                            sx={{ alignSelf: 'flex-start', textAlign: 'left', overflowWrap: 'anywhere' }}>{describe(linked)}</Button>}
                                        <Stack direction='row' alignItems='flex-start' spacing={1}>
                                            <Button size='small' onClick={() => { setAdding(false); setEditing(id); }}>{text.edit}</Button>
                                            <RemovePlaceNoteButton workspaceId={workspaceId} row={row} />
                                        </Stack>
                                    </Stack>
                                )}
                            </Paper>
                        );
                    })}
                </Stack>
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
        <Stack component='section' spacing={2} maxWidth={760}>
            <Box><Button component={Link} to={workspace ? `/farming?workspace=${encodeURIComponent(workspace)}` : '/farming'}>{text.back}</Button></Box>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Typography>{text.intro}</Typography>
            <QueryState isPerforming={isLoading} hasData={!!selected} isAuthorized isSuccess={!isFailed}>
                {selected ? <WorkspacePlaceNotes key={`${workspace}:${attachment?.kind}:${attachment?.key}:${note}`} workspaceId={selected.id} attachment={attachment} note={note} />
                    : <Typography role='status'>{text.noWorkspace}</Typography>}
            </QueryState>
        </Stack>
    );
};
