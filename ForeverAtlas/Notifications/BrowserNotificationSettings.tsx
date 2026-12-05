// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { Box, Button, Checkbox, FormControlLabel, FormGroup, Paper, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { panelPadding, stackedFormSx } from '../Design/responsive';
import { QueryState } from '../Design/QueryState';
import { NotificationDeliverySettings } from './Delivery/Preferences/NotificationDeliverySettings';
import { notificationsText } from './notificationsText';
import { BrowserNotificationContext } from './BrowserNotificationContext';
import { NotificationCategory } from './NotificationCategory';

export const BrowserNotificationSettings = () => {
    const { settings: text, categories } = useTranslation(notificationsText);
    const notifications = useContext(BrowserNotificationContext);
    if (!notifications) return (
        <Typography id='browser-notifications' color='text.secondary'>{text.demoOnly}</Typography>
    );

    const { enabled, permission, enable, disable, setCategory } = notifications;
    return (
        <Paper id='browser-notifications' variant='outlined' component='section' aria-labelledby='browser-notifications-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='browser-notifications-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>
                {text.offByDefault}
            </Typography>
            <Typography color='text.secondary'>
                {text.agenda}
            </Typography>
            <FormGroup>
                {Object.values(NotificationCategory).map(category => (
                    <FormControlLabel key={category} label={categories[category]}
                        control={<Checkbox checked={notifications.categories[category]} onChange={(_, checked) => setCategory(category, checked)} />} />
                ))}
            </FormGroup>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'center', ...stackedFormSx }}>
                {enabled
                    ? <Button variant='outlined' onClick={disable}>{text.turnOff}</Button>
                    : <Button variant='contained' disabled={permission === 'unsupported' || permission === 'denied'} onClick={enable}>{text.turnOn}</Button>}
                {permission === 'unsupported' && <Typography variant='caption' color='text.secondary'>{text.unsupported}</Typography>}
                {permission === 'denied' && <Typography variant='caption' color='text.secondary'>{text.denied}</Typography>}
            </Box>
            <QueryState {...notifications.deliveryQuery}>
                {notifications.deliveryPolicy && <NotificationDeliverySettings key={notifications.workspaceId.toString()}
                    workspaceId={notifications.workspaceId} policy={notifications.deliveryPolicy} />}
            </QueryState>
        </Paper>
    );
};
