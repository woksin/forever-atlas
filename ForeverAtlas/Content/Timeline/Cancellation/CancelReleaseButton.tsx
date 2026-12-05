// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { runCommand } from '../../runCommand';
import { contentText } from '../../contentText';
import { CancelRelease } from './Cancellation';
import { stackedFormSx } from '../../../Design/responsive';

export const CancelReleaseButton = ({ factId, reviewer }: { factId: string; reviewer: string }) => {
    const { cancel } = useTranslation(contentText);
    const [command] = CancelRelease.use();
    const [reason, setReason] = useState('');
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!reason.trim() || busy) return;
        setBusy(true);
        command.factId = Guid.parse(factId);
        command.reviewer = reviewer;
        command.reason = reason;
        const refusal = await runCommand(command, cancel.failed);
        setError(refusal);
        if (!refusal) setReason('');
        setBusy(false);
    };

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', ...stackedFormSx }}>
            <TextField required size='small' label={cancel.reason} value={reason} onChange={e => setReason(e.target.value)} slotProps={{ htmlInput: { maxLength: 500 } }} />
            <Button type='submit' variant='outlined' color='error' disabled={busy || !reason.trim() || !reviewer.trim()}>{cancel.submit}</Button>
            {error && <Alert severity='error' sx={{ flexBasis: '100%' }}>{error}</Alert>}
        </Box>
    );
};
