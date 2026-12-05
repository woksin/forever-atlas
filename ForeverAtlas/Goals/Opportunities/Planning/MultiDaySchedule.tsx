// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import type { FormEvent } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { collectionKindLabels } from '../../../Collections/Goals/collectionKindLabels';
import { QueryState } from '../../../Design/QueryState';
import { MultiDayPlanInWorkspace, type MultiDayPlanInWorkspaceParameters, type PlannedDay } from './MultiDayPlanning';

const dayNumbers = [1, 2, 3, 4, 5, 6, 7];
const utcLabel = (value: Date) => value.toISOString().slice(0, 16).replace('T', ' ');

const ScheduledDay = ({ day }: { day: PlannedDay }) => <li>
    <Typography component='h3' variant='subtitle1'>{day.date} · {day.blocks.reduce((total, block) => total + block.minutes, 0)} of {day.budgetMinutes} min</Typography>
    <Typography variant='body2'>Day window (UTC): {utcLabel(day.startsAtUtc)} to {utcLabel(day.endsAtUtc)}</Typography>
    {day.blocks.length ? <ul>{day.blocks.map(block => <li key={`${block.claims[0].kind}:${block.claims[0].collectibleId}`}>
        {block.sharedRun == null ? 'Solo block' : `Shared run ${block.sharedRun}`} · {block.minutes} min: {block.claims.map(claim => `${collectionKindLabels[claim.kind]} #${claim.collectibleId}`).join(', ')}
    </li>)}</ul> : <Typography variant='body2'>No blocks scheduled.</Typography>}
</li>;

const ScheduleResult = ({ request }: { request: MultiDayPlanInWorkspaceParameters }) => {
    const [result] = MultiDayPlanInWorkspace.use(request);
    const plan = result.data;
    return <QueryState {...result} isEmpty={!plan?.days?.length && !plan?.inputError} emptyMessage='No schedule was returned.'>
        {plan?.inputError ? <Alert severity='warning'>{plan.inputError}</Alert> : plan?.days && <>
            <Typography variant='body2' role='status'>Time zone: {request.timeZoneId}. Pending claims not placed: {plan.unscheduledClaims}.</Typography>
            <ol>{plan.days.map(day => <ScheduledDay key={day.date} day={day} />)}</ol>
        </>}
    </QueryState>;
};

export const MultiDaySchedule = ({ workspaceId }: { workspaceId: Guid }) => {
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
        <Typography component='h2' variant='h2' id='multi-day-plan'>Multi-day opportunity plan</Typography>
        <Typography variant='body2'>Set budgets for seven consecutive dates. Day 1 is the start date; enter 0 to skip a day.</Typography>
        <Typography variant='body2'>Uses your manual run estimates and fills each day in date order, without optimizing across the week. Reset, cooldown, lockout, deadline and other in-game timing constraints are unsupported. The plan does not assign start times or predict drops.</Typography>
        <Stack component='form' spacing={1} alignItems='flex-start' onSubmit={submit} onChange={() => setRequest(undefined)}>
            <TextField name='startDate' label='Start date' type='date' size='small' required slotProps={{ inputLabel: { shrink: true } }} />
            <TextField name='timeZoneId' label='Time zone' size='small' required defaultValue='UTC' helperText='For example, Europe/Paris.' />
            <Stack direction='row' flexWrap='wrap' gap={1}>
                {dayNumbers.map(day => <TextField key={day} name='dayBudget' label={`Day ${day} minutes`} type='number' size='small' required defaultValue={0}
                    sx={{ width: '9rem' }} slotProps={{ htmlInput: { min: 0, max: 480, step: 1 } }} />)}
            </Stack>
            <Button type='submit' variant='outlined'>Plan week</Button>
        </Stack>
        {request && <ScheduleResult request={request} />}
    </section>;
};
