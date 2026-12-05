// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Typography } from '@mui/material';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { gdkpText } from '../gdkpText';
import type { GdkpCashRow } from '../Listing/Listing';
import { RemoveGdkpCash } from './Removing';

export const RemoveGdkpCashButton = ({ workspaceId, entry }: { workspaceId: string; entry: GdkpCashRow }) => {
    const text = useTranslation(gdkpText);
    const [confirm, setConfirm] = useState(false);
    const [command] = RemoveGdkpCash.use();
    const runner = useCommandRunner();
    const remove = () => runner.run(() => {
        command.workspaceId = Guid.parse(workspaceId) as never;
        command.entryId = entry.id as never;
        return command.execute();
    }, text.removeFailed);

    if (!confirm) return <Button size='small' color='error' onClick={() => setConfirm(true)}>{text.remove}</Button>;
    return (
        <Box>
            <Typography variant='body2'>{text.removeTitle}</Typography>
            <Typography variant='caption' component='p'>{text.removeNote}</Typography>
            <Button autoFocus size='small' disabled={runner.busy} onClick={() => { runner.clear(); setConfirm(false); }}>{text.cancel}</Button>
            <Button size='small' color='error' disabled={runner.busy} onClick={remove}>{text.remove}</Button>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Box>
    );
};
