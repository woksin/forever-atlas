// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { Box, Button, Checkbox, FormControlLabel, FormGroup, Paper, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { panelPadding, stackedFormSx } from '../Design/responsive';
import { QueryState } from '../Design/QueryState';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { GoalDeadlineSettings } from './Delivery/GoalDeadline/GoalDeadlineSettings';
import { NotificationDeliverySettings } from './Delivery/Preferences/NotificationDeliverySettings';
import { NotificationDeliveryForWorkspace } from './Delivery/Preferences/Preferences';
import { notificationsText } from './notificationsText';
import { BrowserNotificationContext } from './BrowserNotificationContext';
import { NotificationCategory } from './NotificationCategory';

const DemoNotificationSettings = ({ workspaceId }: { workspaceId: Guid }) => {
    const { settings: text } = useTranslation(notificationsText);
    const [result] = NotificationDeliveryForWorkspace.use({ workspaceId });
    const policy = result.data.find(row => row.id.toString() === workspaceId.toString());
    return (
        <Paper id='browser-notifications' tabIndex={-1} aria-label={text.title} variant='outlined' component='section' sx={{ p: panelPadding, display: 'grid', gap: 1 }}>
            <Typography color='text.secondary'>{text.demoOnly}</Typography>
            <Typography color='text.secondary'>{text.demoPolicy}</Typography>
            <QueryState {...result}>
                {policy && <NotificationDeliverySettings workspaceId={workspaceId} policy={policy} readOnly />}
            </QueryState>
        </Paper>
    );
};

export const BrowserNotificationSettings = () => {
    const { settings: text, categories } = useTranslation(notificationsText);
    const { selected } = useSelectedWorkspace();
    const notifications = useContext(BrowserNotificationContext);
    if (selected?.isDemo) return <DemoNotificationSettings key={selected.id.toString()} workspaceId={selected.id} />;
    if (!notifications) return (
        <Typography id='browser-notifications' tabIndex={-1} color='text.secondary'>{text.demoOnly}</Typography>
    );

    const { enabled, permission, enable, disable, setCategory } = notifications;
    return (
        <Paper id='browser-notifications' tabIndex={-1} variant='outlined' component='section' aria-labelledby='browser-notifications-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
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
            <GoalDeadlineSettings key={notifications.workspaceId.toString()} workspaceId={notifications.workspaceId} />
        </Paper>
    );
};
