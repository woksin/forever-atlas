// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { parseUtcInput } from '../../labels';
import { runCommand } from '../../runCommand';
import { contentText } from '../../contentText';
import { RescheduleRelease } from './Rescheduling';
import { stackedFormSx } from '../../../Design/responsive';

export const RescheduleReleaseForm = ({ factId, reviewer }: { factId: string; reviewer: string }) => {
    const { reschedule } = useTranslation(contentText);
    const [command] = RescheduleRelease.use();
    const [effectiveAt, setEffectiveAt] = useState('');
    const [reason, setReason] = useState('');
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const date = parseUtcInput(effectiveAt);
    const canSubmit = !busy && !!reason.trim() && !!reviewer.trim();

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!date || !canSubmit) return;
        setBusy(true);
        command.factId = Guid.parse(factId);
        command.newEffectiveAt = date;
        command.reviewer = reviewer;
        command.reason = reason;
        const refusal = await runCommand(command, reschedule.failed);
        setError(refusal);
        if (!refusal) {
            setEffectiveAt('');
            setReason('');
        }
        setBusy(false);
    };

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', ...stackedFormSx }}>
            <TextField required size='small' label={reschedule.newDate} type='datetime-local' value={effectiveAt} onChange={e => setEffectiveAt(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <TextField required size='small' label={reschedule.reason} value={reason} onChange={e => setReason(e.target.value)} slotProps={{ htmlInput: { maxLength: 500 } }} />
            <Button type='submit' variant='outlined' disabled={!date || !canSubmit}>{reschedule.submit}</Button>
            {error && <Alert severity='error' sx={{ flexBasis: '100%' }}>{error}</Alert>}
        </Box>
    );
};
