// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Button, Paper, Typography } from '@mui/material';
import { notificationsSupported } from './useAgendaNotifications';

interface Props {
    enabled: boolean;
    permission: NotificationPermission | 'unsupported';
    onEnable: () => void;
    onDisable: () => void;
}

/** The only place the browser permission prompt is requested: an explicit click on the enable button. */
export const AgendaNotificationSettings = ({ enabled, permission, onEnable, onDisable }: Props) => (
    <Paper variant='outlined' component='section' aria-labelledby='agenda-notifications-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
        <Typography id='agenda-notifications-title' variant='h2' component='h2'>Browser notifications</Typography>
        <Typography color='text.secondary'>
            Off by default. When on for this workspace, this browser notifies you about due reminders, mail expiring within 24 hours and
            cooldowns becoming ready, only while the Forever Atlas tab is open. Nothing is pushed from a server, and mail times are as of the last import.
        </Typography>
        <Box sx={{ display: 'flex', gap: 2, alignItems: 'center' }}>
            {enabled
                ? <Button variant='outlined' onClick={onDisable}>Turn off notifications</Button>
                : <Button variant='contained' disabled={!notificationsSupported() || permission === 'denied'} onClick={onEnable}>Turn on notifications</Button>}
            {permission === 'unsupported' && <Typography variant='caption' color='text.secondary'>This browser does not support notifications.</Typography>}
            {permission === 'denied' && <Typography variant='caption' color='text.secondary'>Notifications are blocked for this site in the browser settings.</Typography>}
        </Box>
    </Paper>
);
