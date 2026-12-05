// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { DeleteWorkspace } from './Deletion';

export const WorkspaceDeletion = ({ id, name }: { id: Guid; name: string }) => {
    const [command] = DeleteWorkspace.use();
    const [confirmation, setConfirmation] = useState('');
    const [state, setState] = useState<'idle' | 'deleting' | 'done' | 'failed'>('idle');
    const remove = async () => {
        setState('deleting');
        command.workspaceId = id;
        command.confirmation = confirmation;
        try { setState((await command.execute()).isSuccess ? 'done' : 'failed'); }
        catch { setState('failed'); }
        setConfirmation('');
    };
    return (
        <Stack gap={1.5} alignItems='start'>
            <Alert severity='warning'>This removes {name} and its account projections from Forever Atlas. It does not erase historical events, backups, or connector configuration. Stop sync and remove this workspace’s pairing from the connector. Actual game files are not deleted.</Alert>
            <Typography variant='body2'>For full erasure, export anything you want to keep and follow the documented offline store cleanup process.</Typography>
            <TextField label='Type DELETE to confirm' size='small' value={confirmation} onChange={event => setConfirmation(event.target.value)} disabled={state === 'deleting' || state === 'done'} />
            <Button color='error' variant='outlined' disabled={confirmation !== 'DELETE' || state === 'deleting' || state === 'done'} onClick={remove}>Delete workspace</Button>
            {state === 'failed' && <Alert severity='error'>Could not delete the workspace.</Alert>}
            {state === 'done' && <Alert severity='success'>Workspace deletion recorded.</Alert>}
        </Stack>
    );
};
