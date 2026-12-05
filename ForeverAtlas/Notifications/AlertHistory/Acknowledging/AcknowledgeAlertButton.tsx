// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Stack } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AcknowledgeAlert } from './Acknowledging';

export const AcknowledgeAlertButton = ({ workspaceId, alertId, title }: { workspaceId: Guid; alertId: Guid; title: string }) => {
    const [command] = AcknowledgeAlert.use();
    const [state, setState] = useState<'idle' | 'saving' | 'saved' | 'failed'>('idle');
    const acknowledge = async () => {
        setState('saving');
        command.workspaceId = workspaceId;
        command.alertId = alertId;
        try {
            setState((await command.execute()).isSuccess ? 'saved' : 'failed');
        } catch {
            setState('failed');
        }
    };

    return (
        <Stack alignItems='start' gap={1}>
            <Button variant='outlined' size='small' aria-label={`Acknowledge ${title}`} disabled={state === 'saving' || state === 'saved'} onClick={acknowledge}>
                {state === 'saving' ? 'Acknowledging…' : state === 'saved' ? 'Acknowledged' : 'Acknowledge'}
            </Button>
            {state === 'failed' && <Alert severity='error'>Could not acknowledge this alert. Try again.</Alert>}
        </Stack>
    );
};
