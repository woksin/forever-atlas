// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { DateOnly, type Guid } from '@cratis/fundamentals';
import '../../Design/LabeledField.css';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSubmissionId } from '../SupplyDrives/useSubmissionId';
import { useSupplyCommand } from '../SupplyDrives/useSupplyCommand';
import { nightPickerText } from './nightPickerText';
import { ProposeRaidNights } from './Proposing/Proposing';

const minimumDates = 2;
const maximumDates = 7;
const emptyDates = [{ key: 0, value: '' }, { key: 1, value: '' }];

export const ProposeNightsForm = ({ workspaceId, refresh }: { workspaceId: Guid; refresh: () => Promise<unknown> }) => {
    const text = useTranslation(nightPickerText);
    const format = useMessageFormat();
    const fieldId = useId();
    const [dates, setDates] = useState(emptyDates);
    const nextKey = useRef(emptyDates.length);
    const pollId = useSubmissionId();
    const [propose, setPropose] = ProposeRaidNights.use();
    const { busy, error, run } = useSupplyCommand(refresh, text.failed);
    const change = (next: typeof dates) => {
        setDates(next);
        pollId.edited();
    };
    const complete = dates.every(date => /^\d{4}-\d{2}-\d{2}$/.test(date.value));
    const repeated = complete && new Set(dates.map(date => date.value)).size < dates.length;
    const submit = async () => {
        if (!complete || repeated) return;
        setPropose({ workspaceId, pollId: pollId.id, dates: dates.map(date => DateOnly.parse(date.value)) });
        if (await run(() => propose.execute(), pollId)) setDates(emptyDates);
    };
    return <Surface className='agenda-panel night-poll'>
        <h2 className='agenda-heading'>{text.newPoll}</h2>
        <form className='agenda-stack' onSubmit={event => { event.preventDefault(); void submit(); }}>
            <fieldset className='groups-fieldset agenda-stack' disabled={busy}>
                {dates.map((date, index) => <div key={date.key} className='groups-actions'>
                    <div className='labeled-field'>
                        <label htmlFor={`${fieldId}-${date.key}`}>{format.fill(text.date, { number: index + 1 })}</label>
                        <input id={`${fieldId}-${date.key}`} type='date' max='9999-12-31' value={date.value}
                            onChange={event => change(dates.map(other => other.key === date.key ? { ...other, value: event.target.value } : other))} />
                    </div>
                    {dates.length > minimumDates && <Button type='button' variant='ghost' disabled={busy}
                        onClick={() => change(dates.filter(other => other.key !== date.key))}>{format.fill(text.removeDate, { number: index + 1 })}</Button>}
                </div>)}
                <div className='groups-actions'>
                    {dates.length < maximumDates && <Button type='button' variant='outline' disabled={busy}
                        onClick={() => change([...dates, { key: nextKey.current++, value: '' }])}>{text.addDate}</Button>}
                    <Button type='submit' variant='solid' disabled={busy || !complete || repeated}>{text.propose}</Button>
                </div>
                {repeated && <p role='alert'>{text.repeated}</p>}
                {error && <p role='alert'>{error}</p>}
            </fieldset>
        </form>
    </Surface>;
};
