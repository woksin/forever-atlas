// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { Box, Button, Checkbox, FormControlLabel, FormGroup, Paper, Typography } from '@mui/material';
import { BrowserNotificationContext } from './BrowserNotificationContext';
import { NotificationCategory } from './NotificationCategory';

const categories = {
    [NotificationCategory.Agenda]: 'Agenda',
    [NotificationCategory.MarketAlerts]: 'Market alerts',
    [NotificationCategory.Undercuts]: 'Undercuts',
};

export const BrowserNotificationSettings = () => {
    const notifications = useContext(BrowserNotificationContext);
    if (!notifications) return (
        <Typography id='browser-notifications' color='text.secondary'>Browser notifications are only available in a non-demo workspace.</Typography>
    );

    const { enabled, permission, enable, disable, setCategory } = notifications;
    return (
        <Paper id='browser-notifications' variant='outlined' component='section' aria-labelledby='browser-notifications-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='browser-notifications-title' variant='h2' component='h2'>Browser notifications</Typography>
            <Typography color='text.secondary'>
                Off by default for this workspace and browser. Notifications are sent only while Forever Atlas is open; nothing is pushed from a server.
                Demo data never sends notifications.
            </Typography>
            <Typography color='text.secondary'>
                Agenda covers due reminders, mail expiring within 24 hours and cooldowns becoming ready. Mail times are as of the last import.
            </Typography>
            <FormGroup>
                {Object.values(NotificationCategory).map(category => (
                    <FormControlLabel key={category} label={categories[category]}
                        control={<Checkbox checked={notifications.categories[category]} onChange={(_, checked) => setCategory(category, checked)} />} />
                ))}
            </FormGroup>
            <Box sx={{ display: 'flex', gap: 2, alignItems: 'center' }}>
                {enabled
                    ? <Button variant='outlined' onClick={disable}>Turn off notifications</Button>
                    : <Button variant='contained' disabled={permission === 'unsupported' || permission === 'denied'} onClick={enable}>Turn on notifications</Button>}
                {permission === 'unsupported' && <Typography variant='caption' color='text.secondary'>This browser does not support notifications.</Typography>}
                {permission === 'denied' && <Typography variant='caption' color='text.secondary'>Notifications are blocked for this site in the browser settings.</Typography>}
            </Box>
        </Paper>
    );
};
