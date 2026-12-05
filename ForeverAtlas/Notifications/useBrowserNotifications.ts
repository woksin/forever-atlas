// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLayoutEffect, useMemo, useReducer, useRef } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useRecordAlert } from './AlertHistory/Recording/useRecordAlert';
import { NotificationCategory } from './NotificationCategory';
import { browserPermission, isNotificationPreferenceChange, readBrowserPreferences, setCategoryEnabled, setOptIn } from './browserNotificationPreferences';
import { createDispatcher } from './dispatchNotifications';

/** Workspace-scoped state and delivery, mounted once by the shell. Permission is only requested by the settings button. */
export const useBrowserNotifications = (workspaceId?: Guid) => {
    const [, refresh] = useReducer((revision: number) => revision + 1, 0);
    const activeWorkspace = useRef<Guid | undefined>(undefined);
    const { record, failedWorkspaces } = useRecordAlert();
    const announce = useMemo(() => workspaceId && createDispatcher(workspaceId, () => activeWorkspace.current === workspaceId, record), [workspaceId, record]);

    useLayoutEffect(() => {
        if (!workspaceId) return;
        activeWorkspace.current = workspaceId;
        const update = (event: StorageEvent) => {
            if (isNotificationPreferenceChange(workspaceId, event.key)) refresh();
        };
        window.addEventListener('storage', update);
        window.addEventListener('focus', refresh);
        return () => {
            activeWorkspace.current = undefined;
            window.removeEventListener('storage', update);
            window.removeEventListener('focus', refresh);
        };
    }, [workspaceId, refresh]);

    if (!workspaceId || !announce) return null;
    return {
        ...readBrowserPreferences(workspaceId),
        historyWriteFailed: failedWorkspaces.has(workspaceId.toString()),
        announce,
        enable: async () => {
            if (browserPermission() === 'unsupported') return;
            if (await Notification.requestPermission() === 'granted') setOptIn(workspaceId, true);
            refresh();
        },
        disable: () => {
            setOptIn(workspaceId, false);
            refresh();
        },
        setCategory: (category: NotificationCategory, enabled: boolean) => {
            setCategoryEnabled(workspaceId, category, enabled);
            refresh();
        },
    };
};
