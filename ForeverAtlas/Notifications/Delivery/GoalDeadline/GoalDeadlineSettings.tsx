// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { notificationsText } from '../../notificationsText';
import { SetGoalDeadlineLead } from './GoalDeadline';
import { useGoalDeadlineLead } from './useGoalDeadlineLead';

const DeadlineLeadForm = ({ workspaceId, leadDays }: { workspaceId: Guid; leadDays: number }) => {
    const { goalDeadlines: text } = useTranslation(notificationsText);
    const [command] = SetGoalDeadlineLead.use();
    const [edit, setEdit] = useState<string>();
    const [status, setStatus] = useState<'idle' | 'saving' | 'saved' | 'failed'>('idle');
    const value = edit ?? String(leadDays);
    const days = Number(value);
    const valid = Number.isInteger(days) && days >= 1 && days <= 365;
    const saving = status === 'saving';

    const save = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (saving || !valid || days === leadDays) return;
        setStatus('saving');
        command.workspaceId = workspaceId;
        command.leadDays = days;
        try {
            setStatus((await command.execute()).isSuccess ? 'saved' : 'failed');
        } catch {
            setStatus('failed');
        }
    };

    return (
        <Stack component='form' gap={1.5} alignItems='flex-start' onSubmit={save}>
            <Typography component='h3' variant='h6'>{text.title}</Typography>
            <TextField type='number' size='small' label={text.leadDays} value={value} required disabled={saving}
                helperText={text.hint} slotProps={{ htmlInput: { min: 1, max: 365, step: 1 } }}
                onChange={event => { setEdit(event.target.value); setStatus('idle'); }} />
            <Button type='submit' variant='outlined' disabled={saving || !valid || days === leadDays}>{text.save}</Button>
            {status === 'saved' && <Alert severity='success'>{text.saved}</Alert>}
            {status === 'failed' && <Alert severity='error'>{text.failed}</Alert>}
        </Stack>
    );
};

export const GoalDeadlineSettings = ({ workspaceId }: { workspaceId: Guid }) => {
    const { query, leadDays } = useGoalDeadlineLead(workspaceId);
    return (
        <QueryState {...query}>
            {leadDays !== undefined && <DeadlineLeadForm workspaceId={workspaceId} leadDays={leadDays} />}
        </QueryState>
    );
};
