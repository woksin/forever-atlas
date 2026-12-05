// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type FormEvent } from 'react';
import { Alert, Box, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { attachmentKinds, attachmentType, type AttachmentType } from '../attachmentLinks';
import type { PlaceAttachment } from '../PlaceAttachment';
import type { PlaceNoteGoal, PlaceNoteRow } from '../Listing/Listing';
import { placeNotesText } from '../placeNotesText';
import { SavePlaceNote } from './Saving';

const parseCoordinate = (text: string) => {
    const trimmed = text.trim();
    if (!trimmed) return undefined;
    if (!/^(?:\d+(?:[.,]\d+)?|[.,]\d+)(?:e[+-]?\d+)?$/i.test(trimmed)) return NaN;
    const value = Number(trimmed.replace(',', '.'));
    return value <= 100 ? value : NaN;
};

interface Props {
    workspaceId: Guid;
    goals: PlaceNoteGoal[];
    row?: PlaceNoteRow;
    initialAttachment?: PlaceAttachment;
    onDone: () => void;
}

export const PlaceNoteForm = ({ workspaceId, goals, row, initialAttachment, onDone }: Props) => {
    const text = useTranslation(placeNotesText);
    const details = row?.details;
    const attachment = details?.attachment ?? initialAttachment;
    const [zone, setZone] = useState(details?.zone ?? '');
    const [x, setX] = useState(details?.x?.toString() ?? '');
    const [y, setY] = useState(details?.y?.toString() ?? '');
    const [note, setNote] = useState(details?.note ?? '');
    const [kind, setKind] = useState<AttachmentType | ''>(attachmentType(attachment?.kind) ?? '');
    const [key, setKey] = useState(attachment?.key ?? '');
    const [command] = SavePlaceNote.use();
    const [id] = useState(() => row?.id ?? Guid.parse(crypto.randomUUID()));
    const runner = useCommandRunner(text.saveFailed);
    const xValue = parseCoordinate(x);
    const yValue = parseCoordinate(y);
    const attachmentKey = key.trim();
    const knownGoal = goals.some(goal => goal.id.toString() === attachmentKey);
    const archivedGoal = kind === 'goal' && !knownGoal && !!attachmentKey && attachmentKey === details?.attachment?.key;
    const validItem = /^\d{1,10}$/.test(attachmentKey) && Number(attachmentKey) > 0 && Number(attachmentKey) <= 2_147_483_647;
    const validAttachment = kind === '' || (kind === 'goal' ? knownGoal || archivedGoal : kind === 'item' ? validItem : !!attachmentKey);
    const zoneText = zone.trim();
    const validZone = !!zoneText && new TextEncoder().encode(zoneText).length <= 160 && !/[\p{Cc}\p{Cf}\p{Zl}\p{Zp}|;/]/u.test(zone)
        && !/^(#|(reset|list|arrow|local)(\s|$))/i.test(zoneText);
    const valid = validZone && !!note.trim() && validAttachment && !Number.isNaN(xValue) && !Number.isNaN(yValue);
    const coordinateInput = { inputMode: 'decimal', maxLength: 32 } as const;

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!valid || runner.busy) return;
        const saved = await runner.run(() => {
            command.workspaceId = workspaceId;
            command.noteId = id;
            command.isNew = !row;
            command.details = {
                zone: zoneText, x: xValue, y: yValue, note: note.trim(),
                attachment: kind ? { kind: attachmentKinds[kind], key: kind === 'item' ? String(Number(attachmentKey)) : attachmentKey } : undefined,
            };
            return command.execute();
        });
        if (saved) onDone();
    };

    return (
        <Box component='form' onSubmit={event => void save(event)}>
            <Stack spacing={1.5}>
                <Typography variant='subtitle1' component='h3'>{row ? text.edit : text.add}</Typography>
                <TextField size='small' required label={text.zone} value={zone} onChange={e => setZone(e.target.value)}
                    error={!!zoneText && !validZone} helperText={text.zoneHint} slotProps={{ htmlInput: { maxLength: 80 } }} />
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
                    <TextField size='small' label={text.x} value={x} onChange={e => setX(e.target.value)} slotProps={{ htmlInput: coordinateInput }}
                        error={Number.isNaN(xValue)} helperText={Number.isNaN(xValue) ? text.coordinateError : undefined} />
                    <TextField size='small' label={text.y} value={y} onChange={e => setY(e.target.value)} slotProps={{ htmlInput: coordinateInput }}
                        error={Number.isNaN(yValue)} helperText={Number.isNaN(yValue) ? text.coordinateError : undefined} />
                </Stack>
                <TextField size='small' required multiline minRows={2} label={text.note} value={note} onChange={e => setNote(e.target.value)}
                    slotProps={{ htmlInput: { maxLength: 400 } }} />
                <TextField size='small' select label={text.attach} value={kind} onChange={e => { setKind(e.target.value as AttachmentType | ''); setKey(''); }}>
                    <MenuItem value=''>{text.none}</MenuItem>
                    {(Object.keys(attachmentKinds) as AttachmentType[]).map(name => <MenuItem key={name} value={name}>{text[name]}</MenuItem>)}
                </TextField>
                {kind === 'goal' ? (
                    <TextField size='small' select label={text.goal} value={knownGoal || archivedGoal ? key : ''} onChange={e => setKey(e.target.value)}>
                        <MenuItem value=''>—</MenuItem>
                        {archivedGoal && <MenuItem value={key}>{text.missingGoal}</MenuItem>}
                        {goals.map(goal => <MenuItem key={goal.id.toString()} value={goal.id.toString()}>{goal.name}</MenuItem>)}
                    </TextField>
                ) : kind && <TextField size='small' required label={kind === 'item' ? text.itemId : text.label} value={key} onChange={e => setKey(e.target.value)}
                    error={kind === 'item' && !!attachmentKey && !validItem} slotProps={{ htmlInput: { maxLength: kind === 'item' ? 10 : 100, inputMode: kind === 'item' ? 'numeric' : 'text' } }} />}
                {runner.errors.map((error, index) => <Alert key={index} severity='error'>{error}</Alert>)}
                <Stack direction='row' spacing={1}>
                    <Button variant='contained' type='submit' disabled={!valid || runner.busy}>{text.save}</Button>
                    <Button onClick={onDone} disabled={runner.busy}>{text.cancel}</Button>
                </Stack>
            </Stack>
        </Box>
    );
};
