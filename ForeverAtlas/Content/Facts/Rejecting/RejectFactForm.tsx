// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, MenuItem, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { RejectContentFact } from './Rejecting';
import { FactRejectionReason } from '../../FactRejectionReason';
import { rejectionReasonLabels } from '../../labels';
import { runCommand } from '../../runCommand';
import { contentText } from '../../contentText';
import { stackedFormSx } from '../../../Design/responsive';

/** Rejects a tentative fact with a reason; the fact stays on the timeline as rejected. */
export const RejectFactForm = ({ factId, reviewer }: { factId: string; reviewer: string }) => {
    const { labels, reject } = useTranslation(contentText);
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
        setError(await runCommand(command, reject.failed));
        setBusy(false);
    };

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', ...stackedFormSx }}>
            <TextField select size='small' label={reject.reason} value={reason} onChange={e => setReason(Number(e.target.value))} sx={{ minWidth: { sm: 240 } }}>
                {(Object.entries(rejectionReasonLabels(labels.rejectionReason)) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
            </TextField>
            <Button type='submit' variant='outlined' color='error' disabled={busy || !reviewer.trim()}>{reject.submit}</Button>
            {error && <Alert severity='error' sx={{ flexBasis: '100%' }}>{error}</Alert>}
        </Box>
    );
};
