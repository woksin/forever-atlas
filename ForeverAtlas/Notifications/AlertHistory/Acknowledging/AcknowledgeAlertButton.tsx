// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Button, Stack } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { notificationsText } from '../../notificationsText';
import { AcknowledgeAlert } from './Acknowledging';

export const AcknowledgeAlertButton = ({ workspaceId, alertId, title }: { workspaceId: Guid; alertId: Guid; title: string }) => {
    const { acknowledge: text } = useTranslation(notificationsText);
    const format = useMessageFormat();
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
            <Button variant='outlined' size='small' aria-label={format.fill(text.ariaLabel, { title })} disabled={state === 'saving' || state === 'saved'} onClick={acknowledge}>
                {state === 'saving' ? text.saving : state === 'saved' ? text.saved : text.idle}
            </Button>
            <span role='status' style={{ position: 'absolute', width: 1, height: 1, overflow: 'hidden', clip: 'rect(0 0 0 0)' }}>{state === 'saved' ? text.saved : ''}</span>
            {state === 'failed' && <Alert severity='error'>{text.failed}</Alert>}
        </Stack>
    );
};
