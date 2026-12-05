// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, TextField } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { VerifyContentFact } from './Verifying';
import { parseUtcInput } from '../../labels';
import { runCommand } from '../../runCommand';
import { contentText } from '../../contentText';
import { stackedFormSx } from '../../../Design/responsive';

export interface VerifyFactFormProps {
    factId: string;
    reviewer: string;
    /** Proposed effective instant as a `datetime-local` value, used unless the reviewer corrects it. */
    proposedEffectiveAt: string;
}

/** Human verification of a tentative fact; the reviewer may correct the effective instant. */
export const VerifyFactForm = ({ factId, reviewer, proposedEffectiveAt }: VerifyFactFormProps) => {
    const { verify } = useTranslation(contentText);
    const [command] = VerifyContentFact.use();
    const [effectiveAt, setEffectiveAt] = useState(proposedEffectiveAt);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        setBusy(true);
        command.factId = Guid.parse(factId);
        command.verifier = reviewer;
        command.effectiveAt = parseUtcInput(effectiveAt) as never;
        setError(await runCommand(command, verify.failed));
        setBusy(false);
    };

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', ...stackedFormSx }}>
            <TextField size='small' label={verify.effectiveAt} type='datetime-local' value={effectiveAt} onChange={e => setEffectiveAt(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            <Button type='submit' variant='contained' color='success' disabled={busy || !reviewer.trim()}>{verify.submit}</Button>
            {error && <Alert severity='error' sx={{ flexBasis: '100%' }}>{error}</Alert>}
        </Box>
    );
};
