// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext } from 'react';
import { Button, Checkbox, Surface } from '@cratis/components/Common';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../Design/QueryState';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { GoalDeadlineSettings } from './Delivery/GoalDeadline/GoalDeadlineSettings';
import { NotificationDeliverySettings } from './Delivery/Preferences/NotificationDeliverySettings';
import { NotificationDeliveryForWorkspace } from './Delivery/Preferences/Preferences';
import { notificationsText } from './notificationsText';
import { BrowserNotificationContext } from './BrowserNotificationContext';
import { NotificationCategory } from './NotificationCategory';
import './BrowserNotificationSettings.css';

const DemoNotificationSettings = ({ workspaceId }: { workspaceId: Guid }) => {
    const { settings: text } = useTranslation(notificationsText);
    const [result] = NotificationDeliveryForWorkspace.use({ workspaceId });
    const policy = result.data.find(row => row.id.toString() === workspaceId.toString());
    return (
        <Surface as='section' id='browser-notifications' tabIndex={-1} aria-label={text.title} className='browser-notification-settings browser-notification-settings--demo'>
            <p className='browser-notification-settings__secondary'>{text.demoOnly}</p>
            <p className='browser-notification-settings__secondary'>{text.demoPolicy}</p>
            <QueryState {...result} hasData={result.hasData}>
                {policy && <NotificationDeliverySettings workspaceId={workspaceId} policy={policy} readOnly />}
            </QueryState>
        </Surface>
    );
};

export const BrowserNotificationSettings = () => {
    const { settings: text, categories } = useTranslation(notificationsText);
    const { selected } = useSelectedWorkspace();
    const notifications = useContext(BrowserNotificationContext);
    if (selected?.isDemo) return <DemoNotificationSettings key={selected.id.toString()} workspaceId={selected.id} />;
    if (!notifications) return (
        <p id='browser-notifications' tabIndex={-1} className='browser-notification-settings__secondary'>{text.demoOnly}</p>
    );

    const { enabled, permission, enable, disable, setCategory } = notifications;
    return (
        <Surface as='section' id='browser-notifications' tabIndex={-1} aria-labelledby='browser-notifications-title' className='browser-notification-settings'>
            <h2 id='browser-notifications-title' className='browser-notification-settings__title'>{text.title}</h2>
            <p className='browser-notification-settings__secondary'>{text.offByDefault}</p>
            <p className='browser-notification-settings__secondary'>{text.agenda}</p>
            <div className='browser-notification-settings__categories'>
                {Object.values(NotificationCategory).map(category => (
                    <Checkbox key={category} className='browser-notification-settings__category' label={categories[category]}
                        checked={notifications.categories[category]} onChange={checked => setCategory(category, checked)} />
                ))}
            </div>
            <div className='browser-notification-settings__actions'>
                <Button className='browser-notification-settings__action' variant={enabled ? 'outline' : 'solid'}
                    disabled={!enabled && (permission === 'unsupported' || permission === 'denied')} onClick={enabled ? disable : enable}>
                    {enabled ? text.turnOff : text.turnOn}
                </Button>
                {permission === 'unsupported' && <span className='browser-notification-settings__permission'>{text.unsupported}</span>}
                {permission === 'denied' && <span className='browser-notification-settings__permission'>{text.denied}</span>}
            </div>
            <QueryState {...notifications.deliveryQuery} hasData={notifications.deliveryQuery.hasData}>
                {notifications.deliveryPolicy && <NotificationDeliverySettings key={notifications.workspaceId.toString()}
                    workspaceId={notifications.workspaceId} policy={notifications.deliveryPolicy} />}
            </QueryState>
            <GoalDeadlineSettings key={notifications.workspaceId.toString()} workspaceId={notifications.workspaceId} />
        </Surface>
    );
};
