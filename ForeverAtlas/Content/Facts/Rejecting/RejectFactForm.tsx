// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { RejectContentFact } from './Rejecting';
import { FactRejectionReason } from '../../FactRejectionReason';
import { rejectionReasonLabels } from '../../labels';
import { runCommand } from '../../runCommand';

/** Rejects a tentative fact with a reason; the fact stays on the timeline as rejected. */
export const RejectFactForm = ({ factId, reviewer }: { factId: string; reviewer: string }) => {
    const [command] = RejectContentFact.use();
    const [reason, setReason] = useState<FactRejectionReason>(FactRejectionReason.notSupportedBySource);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        setBusy(true);
        command.factId = Guid.parse(factId);
        command.reviewer = reviewer;
        command.reason = reason;
        setError(await runCommand(command, 'The fact could not be rejected.'));
        setBusy(false);
    };

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
            <TextField select size='small' label='Reason' value={reason} onChange={e => setReason(Number(e.target.value))} sx={{ minWidth: 240 }}>
                {(Object.entries(rejectionReasonLabels) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
            </TextField>
            <Button type='submit' variant='outlined' color='error' disabled={busy || !reviewer.trim()}>Reject</Button>
            {error && <Alert severity='error' sx={{ flexBasis: '100%' }}>{error}</Alert>}
        </Box>
    );
};
