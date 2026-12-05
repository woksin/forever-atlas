// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useEffect, useRef } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { BrowserNotificationContext } from '../../Notifications/BrowserNotificationContext';
import { NotificationCategory } from '../../Notifications/NotificationCategory';
import { notificationsText } from '../../Notifications/notificationsText';
import type { GoalProgress } from '../goalProgress';
import { goalAlertKey } from './goalAlertKeys';

/** The live milestone log is the trigger. Its initial snapshot is history, not a new alert. */
export const useReachedGoalNotifications = (observed: ReadonlySet<string> | undefined, reached: readonly GoalProgress[]) => {
    const announce = useContext(BrowserNotificationContext)?.announce;
    const { goalAlerts: text } = useTranslation(notificationsText);
    const previous = useRef<ReadonlySet<string> | undefined>(undefined);

    useEffect(() => {
        if (!observed) return;
        const before = previous.current;
        previous.current = observed;
        if (!before) return;
        announce?.(NotificationCategory.Agenda, reached
            .filter(goal => observed.has(goal.key) && !before.has(goal.key))
            .map(goal => ({
                key: goalAlertKey(goal.key, 'observed-reached'),
                title: text.reached,
                body: goal.name,
                characterId: goal.ownerIds.length === 1 ? goal.ownerIds[0] : undefined,
            })));
    }, [announce, observed, reached, text]);
};
