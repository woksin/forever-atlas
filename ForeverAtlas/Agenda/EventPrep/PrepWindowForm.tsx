// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Checkbox, FormControlLabel, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { ClientObservationsInWorkspace, type ClientObservationsView } from '../../Accounts/Import/ClientObservations/Listing';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { fromLocalInput, toLocalInput } from '../../Farming/money';
import { itemName, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CreatePrepWindow } from './Creating/Creating';
import { EditPrepWindow } from './Editing/Editing';
import type { PrepWindow } from './Listing/Listing';
import { prepWindowText } from './prepWindowText';

interface Props {
    workspaceId: Guid;
    window?: PrepWindow;
    wantedIds: readonly number[];
    names: ItemNames;
    now: Date;
    onCancel: () => void;
    onSaved: () => void;
}

type CalendarSighting = ClientObservationsView["calendar"][number];

const calendarKey = (calendar?: CalendarSighting | null) => calendar
    ? JSON.stringify([calendar.kind, calendar.title, new Date(calendar.observedAt).getTime(), new Date(calendar.reportedEndAt).getTime()])
    : '';

export const PrepWindowForm = ({ workspaceId, window, wantedIds, names, now, onCancel, onSaved }: Props) => {
    const text = useTranslation(prepWindowText);
    const format = useMessageFormat();
    const runner = useCommandRunner(text.saveFailed);
    const [create, setCreate] = CreatePrepWindow.use();
    const [edit, setEdit] = EditPrepWindow.use();
    const [observations] = ClientObservationsInWorkspace.use({ workspaceId });
    const details = window?.details;
    const [title, setTitle] = useState(details?.title ?? '');
    const [place, setPlace] = useState(details?.place ?? '');
    const [playerNote, setPlayerNote] = useState(details?.playerNote ?? '');
    const [lead, setLead] = useState(String(details?.leadHours ?? 24));
    const [start, setStart] = useState(details ? toLocalInput(new Date(details.startsAt)) : '');
    const [end, setEnd] = useState(details ? toLocalInput(new Date(details.endsAt)) : '');
    const [calendar, setCalendar] = useState<CalendarSighting | undefined>(details?.calendar ?? undefined);
    const [itemIds, setItemIds] = useState(details?.itemIds ?? []);
    const sightings = new Map<string, CalendarSighting>();
    if (calendar) sightings.set(calendarKey(calendar), calendar);
    if (observations.isSuccess && observations.isAuthorized) {
        const current = observations.data.find(row => String(row.workspaceId) === String(workspaceId));
        for (const sighting of current?.calendar ?? []) {
            if (new Date(sighting.reportedEndAt) > now) sightings.set(calendarKey(sighting), sighting);
        }
    }
    const chooseSighting = (value: string) => {
        const sighting = sightings.get(value);
        setCalendar(sighting);
        if (!sighting) return;
        setTitle(sighting.title);
        setStart(toLocalInput(new Date(sighting.observedAt)));
        setEnd(toLocalInput(new Date(sighting.reportedEndAt)));
    };
    const startsAt = calendar ? new Date(calendar.observedAt) : details && start === toLocalInput(new Date(details.startsAt))
        ? new Date(details.startsAt) : fromLocalInput(start);
    const endsAt = calendar ? new Date(calendar.reportedEndAt) : details && end === toLocalInput(new Date(details.endsAt))
        ? new Date(details.endsAt) : fromLocalInput(end);
    const leadHours = Number(lead);
    const valid = title.trim() && place.trim() && lead.trim() && Number.isInteger(leadHours) && leadHours >= 0 && leadHours <= 720;
    const choices = [...new Set([...wantedIds, ...(details?.itemIds ?? [])])]
        .sort((left, right) => itemName(left, names).localeCompare(itemName(right, names), format.locale));

    const save = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (runner.busy || !valid || !startsAt || !endsAt || startsAt >= endsAt) return;
        const values = {
            workspaceId, windowId: window?.id ?? Guid.create(),
            details: { title, place, startsAt, endsAt, leadHours, itemIds, playerNote, calendar },
        };
        const saved = await runner.run(() => {
            if (window) {
                setEdit(values);
                return edit.execute();
            }
            setCreate(values);
            return create.execute();
        });
        if (saved) onSaved();
    };

    return <Stack component='form' onSubmit={save} spacing={1.5} className='atlas-no-print'>
        <Typography component='h3' variant='h6'>{window ? text.edit : text.add}</Typography>
        {(sightings.size > 0 || observations.isPerforming) && <TextField select size='small' label={text.source}
            value={calendarKey(calendar)} onChange={event => chooseSighting(event.target.value)}>
            <MenuItem value=''>{text.typed}</MenuItem>
            {[...sightings].map(([key, sighting]) => <MenuItem key={key} value={key}>
                {format.fill(text.sightingOption, { event: sighting.title, date: format.instant(sighting.observedAt) })}
            </MenuItem>)}
        </TextField>}
        {calendar && <Typography variant='body2'>{format.fill(text.sighting, { event: calendar.title })}</Typography>}
        <TextField required size='small' label={text.title} value={title} onChange={event => setTitle(event.target.value)} slotProps={{ htmlInput: { maxLength: 128 } }} />
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
            <TextField required size='small' type='datetime-local' label={text.start} value={start}
                onChange={event => { setStart(event.target.value); setCalendar(undefined); }} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField required size='small' type='datetime-local' label={text.end} value={end}
                onChange={event => { setEnd(event.target.value); setCalendar(undefined); }} slotProps={{ inputLabel: { shrink: true } }} />
        </Stack>
        <Typography variant='caption' color='text.secondary'>{text.datesHint}</Typography>
        <TextField required size='small' label={text.placeInput} value={place} onChange={event => setPlace(event.target.value)} slotProps={{ htmlInput: { maxLength: 240 } }} />
        <TextField size='small' label={text.noteInput} value={playerNote} onChange={event => setPlayerNote(event.target.value)} slotProps={{ htmlInput: { maxLength: 240 } }} />
        <TextField required size='small' type='number' label={text.lead} helperText={text.leadHint} value={lead}
            onChange={event => setLead(event.target.value)} slotProps={{ htmlInput: { min: 0, max: 720, step: 1 } }} />
        <Stack component='fieldset' sx={{ m: 0, minWidth: 0 }}>
            <Typography component='legend' variant='subtitle2'>{text.list}</Typography>
            <Typography variant='body2'>{choices.length ? text.itemLimit : text.noWanted}</Typography>
            {choices.map(id => <FormControlLabel key={id} label={itemName(id, names)} control={<Checkbox size='small'
                checked={itemIds.includes(id)} disabled={!itemIds.includes(id) && (!wantedIds.includes(id) || itemIds.length >= 50)}
                onChange={(_, checked) => setItemIds(current => checked ? [...current, id] : current.filter(item => item !== id))} />} />)}
        </Stack>
        {runner.errors.map((message, index) => <Alert key={index} severity='error'>{message}</Alert>)}
        <Stack direction='row' spacing={1}>
            <Button variant='contained' type='submit' disabled={runner.busy || !valid || !startsAt || !endsAt || startsAt >= endsAt}>{text.save}</Button>
            <Button disabled={runner.busy} onClick={onCancel}>{text.cancel}</Button>
        </Stack>
    </Stack>;
};
