// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect, useRef, useState } from 'react';
import { AgendaItem } from '../agendaItems';
import { notificationsFor } from './agendaNotifications';

const enabledKey = (workspaceId: string) => `forever-atlas.agenda.notifications.${workspaceId}`;
const announcedKey = (workspaceId: string) => `forever-atlas.agenda.announced.${workspaceId}`;

export const notificationsSupported = (): boolean => typeof window !== 'undefined' && 'Notification' in window;

const readAnnounced = (workspaceId: string): Set<string> => {
    try {
        return new Set<string>(JSON.parse(sessionStorage.getItem(announcedKey(workspaceId)) ?? '[]'));
    } catch {
        return new Set();
    }
};

/**
 * Opt-in browser notifications for one workspace. The permission prompt is raised only from {@link enable}, which the
 * settings button calls. Notifications fire only while this tab is open; nothing is pushed from a server.
 */
export const useAgendaNotifications = (workspaceId: string, items: AgendaItem[], now: Date, nameOf: (id?: string) => string) => {
    const [enabled, setEnabled] = useState(() => localStorage.getItem(enabledKey(workspaceId)) === 'on');
    const [permission, setPermission] = useState<NotificationPermission | 'unsupported'>(() => notificationsSupported() ? Notification.permission : 'unsupported');
    const previousCheck = useRef(new Date());
    const announced = useRef<Set<string>>(readAnnounced(workspaceId));

    const enable = useCallback(async () => {
        if (!notificationsSupported()) return;
        const result = await Notification.requestPermission();
        setPermission(result);
        if (result === 'granted') {
            localStorage.setItem(enabledKey(workspaceId), 'on');
            setEnabled(true);
        }
    }, [workspaceId]);

    const disable = useCallback(() => {
        localStorage.removeItem(enabledKey(workspaceId));
        setEnabled(false);
    }, [workspaceId]);

    useEffect(() => {
        const since = previousCheck.current;
        previousCheck.current = now;
        if (!enabled || permission !== 'granted') return;
        const fresh = notificationsFor(items, now, since, nameOf).filter(notification => !announced.current.has(notification.key));
        if (fresh.length === 0) return;
        for (const notification of fresh) {
            announced.current.add(notification.key);
            new Notification(notification.title, { body: notification.body, tag: notification.key });
        }
        sessionStorage.setItem(announcedKey(workspaceId), JSON.stringify([...announced.current].slice(-200)));
    }, [items, now, enabled, permission, nameOf, workspaceId]);

    return { enabled: enabled && permission === 'granted', permission, enable, disable };
};
