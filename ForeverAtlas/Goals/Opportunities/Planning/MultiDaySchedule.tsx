// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import type { FormEvent } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { useCollectionKindLabels } from '../../../Collections/Goals/collectionKindLabels';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { goalsText } from '../../goalsText';

import { QueryState } from '../../../Design/QueryState';
import { MultiDayPlanInWorkspace, type MultiDayPlanInWorkspaceParameters, type PlannedDay } from './MultiDayPlanning';

const dayNumbers = [1, 2, 3, 4, 5, 6, 7];
const utcLabel = (value: Date) => value.toISOString().slice(0, 16).replace('T', ' ');

const ScheduledDay = ({ day }: { day: PlannedDay }) => {
    const { plan, schedule: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const collectionKindLabels = useCollectionKindLabels();
    return <li>
    <Typography component='h3' variant='subtitle1'>{format.fill(text.dayHeading, { date: day.date, used: day.blocks.reduce((total, block) => total + block.minutes, 0), budget: day.budgetMinutes })}</Typography>
    <Typography variant='body2'>{format.fill(text.window, { start: utcLabel(day.startsAtUtc), end: utcLabel(day.endsAtUtc) })}</Typography>
    {day.blocks.length ? <ul>{day.blocks.map(block => <li key={`${block.claims[0].kind}:${block.claims[0].collectibleId}`}>
        {format.fill(plan.block, {
            kind: block.sharedRun == null ? plan.solo : format.fill(plan.shared, { run: block.sharedRun }),
            minutes: block.minutes,
            claims: block.claims.map(claim => format.fill(plan.claim, { kind: collectionKindLabels[claim.kind], id: claim.collectibleId })).join(', '),
        })}
    </li>)}</ul> : <Typography variant='body2'>{text.noBlocks}</Typography>}
</li>;
};

const ScheduleResult = ({ request }: { request: MultiDayPlanInWorkspaceParameters }) => {
    const { schedule: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const [result] = MultiDayPlanInWorkspace.use(request);
    const plan = result.data;
    return <QueryState {...result} isEmpty={!plan?.days?.length && !plan?.inputError} emptyMessage={text.empty}>
        {plan?.inputError ? <Alert severity='warning'>{plan.inputError}</Alert> : plan?.days && <>
            <Typography variant='body2' role='status'>{format.fill(text.summary, { zone: request.timeZoneId, count: plan.unscheduledClaims })}</Typography>
            <ol>{plan.days.map(day => <ScheduledDay key={day.date} day={day} />)}</ol>
        </>}
    </QueryState>;
};

export const MultiDaySchedule = ({ workspaceId }: { workspaceId: Guid }) => {
    const { schedule: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const [request, setRequest] = useState<MultiDayPlanInWorkspaceParameters>();
    const submit = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const fields = new FormData(event.currentTarget);
        setRequest({
            workspaceId,
            startDate: String(fields.get('startDate')),
            timeZoneId: String(fields.get('timeZoneId')).trim(),
            dailyBudgets: fields.getAll('dayBudget').map(Number),
        });
    };

    return <section aria-labelledby='multi-day-plan'>
        <Typography component='h2' variant='h2' id='multi-day-plan'>{text.title}</Typography>
        <Typography variant='body2'>{text.intro}</Typography>
        <Typography variant='body2'>{text.rules}</Typography>
        <Stack component='form' spacing={1} alignItems='flex-start' onSubmit={submit} onChange={() => setRequest(undefined)}>
            <TextField name='startDate' label={text.startDate} type='date' size='small' required slotProps={{ inputLabel: { shrink: true } }} />
            <TextField name='timeZoneId' label={text.timeZone} size='small' required defaultValue='UTC' helperText={text.timeZoneHelp} />
            <Stack direction='row' flexWrap='wrap' gap={1}>
                {dayNumbers.map(day => <TextField key={day} name='dayBudget' label={format.fill(text.dayMinutes, { day })} type='number' size='small' required defaultValue={0}
                    sx={{ width: '9rem' }} slotProps={{ htmlInput: { min: 0, max: 480, step: 1 } }} />)}
            </Stack>
            <Button type='submit' variant='outlined'>{text.planWeek}</Button>
        </Stack>
        {request && <ScheduleResult request={request} />}
    </section>;
};
