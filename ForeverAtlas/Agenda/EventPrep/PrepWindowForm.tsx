// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Checkbox, NumberInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { ClientObservationsInWorkspace, type ClientObservationsView } from '../../Accounts/Import/ClientObservations/Listing';
import '../../Design/LabeledField.css';
import { fromLocalInput, toLocalInput } from '../../Farming/money';
import { itemName, type ItemNames } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CreatePrepWindow } from './Creating/Creating';
import { EditPrepWindow } from './Editing/Editing';
import type { PrepWindow } from './Listing/Listing';
import { prepWindowText } from './prepWindowText';
import { PrepWindowFormViewModel } from './PrepWindowFormViewModel';
import '../agenda.css';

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

export const PrepWindowForm = withViewModel<PrepWindowFormViewModel, Props>(PrepWindowFormViewModel, ({ viewModel: runner, props: { workspaceId, window, wantedIds, names, now, onCancel, onSaved } }) => {
    const text = useTranslation(prepWindowText);
    const format = useMessageFormat();
    const fieldId = useId();
    const [create, setCreate] = CreatePrepWindow.use();
    const [edit, setEdit] = EditPrepWindow.use();
    const [observations] = ClientObservationsInWorkspace.use({ workspaceId });
    const details = window?.details;
    const [title, setTitle] = useState(details?.title ?? '');
    const [place, setPlace] = useState(details?.place ?? '');
    const [playerNote, setPlayerNote] = useState(details?.playerNote ?? '');
    const [lead, setLead] = useState<number | null>(details?.leadHours ?? 24);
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
    const leadHours = lead ?? Number.NaN;
    const valid = title.trim() && place.trim() && lead !== null && Number.isInteger(leadHours) && leadHours >= 0 && leadHours <= 720;
    const choices = [...new Set([...wantedIds, ...(details?.itemIds ?? [])])]
        .sort((left, right) => itemName(left, names).localeCompare(itemName(right, names), format.locale));

    const save = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (runner.busy || !valid || !startsAt || !endsAt || startsAt >= endsAt) return;
        const values = {
            workspaceId, windowId: window?.id ?? Guid.create(),
            details: { title, place, startsAt, endsAt, leadHours, itemIds, playerNote, calendar },
        };
        const saved = await runner.save(!!window, values, create, setCreate, edit, setEdit, text.saveFailed);
        if (saved) onSaved();
    };

    return <form onSubmit={save} className='agenda-stack atlas-no-print'>
        <h3 className='agenda-heading'>{window ? text.edit : text.add}</h3>
        {(sightings.size > 0 || observations.isPerforming) && <LabeledDropdown label={text.source}
            value={calendarKey(calendar)} onChange={chooseSighting}
            options={[{ value: '', label: text.typed }, ...[...sightings].map(([key, sighting]) => ({
                value: key, label: format.fill(text.sightingOption, { event: sighting.title, date: format.instant(sighting.observedAt) }),
            }))]} />}
        {calendar && <p className='agenda-text agenda-text--small'>{format.fill(text.sighting, { event: calendar.title })}</p>}
        <LabeledTextInput required label={text.title} value={title} onChange={setTitle} maxLength={128} />
        <div className='agenda-fields agenda-fields--stack'>
            <div className='labeled-field'>
                <label htmlFor={`${fieldId}-start`}>{text.start}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
                <input id={`${fieldId}-start`} required type='datetime-local' value={start}
                    onChange={event => { setStart(event.target.value); setCalendar(undefined); }} />
            </div>
            <div className='labeled-field'>
                <label htmlFor={`${fieldId}-end`}>{text.end}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
                <input id={`${fieldId}-end`} required type='datetime-local' value={end}
                    onChange={event => { setEnd(event.target.value); setCalendar(undefined); }} />
            </div>
        </div>
        <span className='agenda-caption agenda-secondary'>{text.datesHint}</span>
        <LabeledTextInput required label={text.placeInput} value={place} onChange={setPlace} maxLength={240} />
        <LabeledTextInput label={text.noteInput} value={playerNote} onChange={setPlayerNote} maxLength={240} />
        <div className='labeled-field'>
            <label htmlFor={`${fieldId}-lead`}>{text.lead}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
            <NumberInput id={`${fieldId}-lead`} required value={lead} onChange={setLead}
                maximumFractionDigits={20} useGrouping={false} description={text.leadHint} />
        </div>
        <fieldset className='agenda-fieldset'>
            <legend className='agenda-text agenda-strong'>{text.list}</legend>
            <p className='agenda-text agenda-text--small'>{choices.length ? text.itemLimit : text.noWanted}</p>
            {choices.map(id => <Checkbox key={id} label={itemName(id, names)}
                checked={itemIds.includes(id)} disabled={!itemIds.includes(id) && (!wantedIds.includes(id) || itemIds.length >= 50)}
                onChange={checked => setItemIds(current => checked ? [...current, id] : current.filter(item => item !== id))} />)}
        </fieldset>
        {runner.errors.map((message, index) => <div key={index} role='alert'><Message severity='error' text={message} live={false} /></div>)}
        <div className='agenda-inline'>
            <Button type='submit' disabled={runner.busy || !valid || !startsAt || !endsAt || startsAt >= endsAt}>{text.save}</Button>
            <Button variant='ghost' disabled={runner.busy} onClick={onCancel}>{text.cancel}</Button>
        </div>
    </form>;
});
