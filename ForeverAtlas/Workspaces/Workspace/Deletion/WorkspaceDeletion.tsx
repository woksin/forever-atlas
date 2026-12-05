// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspacesText } from '../../workspacesText';
import { DeleteWorkspace } from './Deletion';
import { rememberDeletedWorkspace, WorkspaceErasure } from '../Erasure/WorkspaceErasure';

export const WorkspaceDeletion = ({ id, name }: { id: Guid; name: string }) => {
    const { deletion: text } = useTranslation(workspacesText);
    const format = useMessageFormat();
    const [command] = DeleteWorkspace.use();
    const [confirmation, setConfirmation] = useState('');
    const [state, setState] = useState<'idle' | 'deleting' | 'done' | 'failed'>('idle');
    const remove = async () => {
        setState('deleting');
        command.workspaceId = id;
        command.confirmation = confirmation;
        try {
            const result = await command.execute();
            if (result.isSuccess) rememberDeletedWorkspace(id.toString());
            setState(result.isSuccess ? 'done' : 'failed');
        }
        catch { setState('failed'); }
        setConfirmation('');
    };
    return (
        <Stack gap={1.5} alignItems={{ xs: 'stretch', sm: 'start' }}>
            <Alert severity='warning'>{format.fill(text.warning, { name })}</Alert>
            <Typography variant='body2'>{text.erasure}</Typography>
            <TextField label={text.confirmLabel} size='small' value={confirmation} onChange={event => setConfirmation(event.target.value)} disabled={state === 'deleting' || state === 'done'} />
            <Button color='error' variant='outlined' disabled={confirmation !== 'DELETE' || state === 'deleting' || state === 'done'} onClick={remove}>{text.delete}</Button>
            {state === 'failed' && <Alert severity='error'>{text.failed}</Alert>}
            {state === 'done' && <>
                <Alert severity='success'>{text.done}</Alert>
                <WorkspaceErasure id={id.toString()} />
            </>}
        </Stack>
    );
};
