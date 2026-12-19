// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect, useLayoutEffect, useMemo, useReducer, useRef } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useNavigate } from 'react-router-dom';
import { useRecordAlert } from './AlertHistory/Recording/useRecordAlert';
import { useRecordHeldAlert } from './AlertDelivery/Recording/useRecordHeldAlert';
import { defaultDeliveryPolicy } from './Delivery/Preferences/DeliveryPolicy';
import { NotificationDeliveryForWorkspace } from './Delivery/Preferences/Preferences';
import type { NotificationCandidate } from './NotificationCandidate';
import { NotificationCategory } from './NotificationCategory';
import { browserPermission, isNotificationPreferenceChange, isOptedIn, readBrowserPreferences, setCategoryEnabled, setOptIn } from './browserNotificationPreferences';
import { createDispatcher } from './dispatchNotifications';
import { clearHeldNotifications } from './notificationHistory';
import { notificationsText } from './notificationsText';

const summaryCheckMs = 30000;

/** Workspace-scoped state and delivery, mounted once by the shell. Permission is only requested by the settings button. */
export const useBrowserNotifications = (workspaceId?: Guid) => {
    const [, refresh] = useReducer((revision: number) => revision + 1, 0);
    const { record, failedWorkspaces } = useRecordAlert();
    const { record: recordHeld, failedWorkspaces: heldFailures } = useRecordHeldAlert();
    const { delivery: text } = useTranslation(notificationsText);
    const navigate = useNavigate();
    const [deliveryQuery] = NotificationDeliveryForWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const deliveryPolicy = deliveryQuery.isReady && deliveryQuery.isSuccess && deliveryQuery.isAuthorized
        ? deliveryQuery.data.find(row => row.id.toString() === workspaceId?.toString()) ?? defaultDeliveryPolicy
        : undefined;
    const latest = useRef({ workspaceId, deliveryPolicy, text, navigate });
    useLayoutEffect(() => {
        latest.current = { workspaceId, deliveryPolicy, text, navigate };
        return () => { latest.current.workspaceId = undefined; };
    }, [workspaceId, deliveryPolicy, text, navigate]);

    const dispatcher = useMemo(() => workspaceId && createDispatcher(workspaceId, {
        policy: () => latest.current.workspaceId === workspaceId ? latest.current.deliveryPolicy : undefined,
        text: () => latest.current.text,
        navigate: path => latest.current.navigate(path),
        record,
        recordHeld,
    }), [workspaceId, record, recordHeld]);
    const browser = workspaceId && readBrowserPreferences(workspaceId);
    const enabled = browser?.enabled ?? false;
    const permission = browser?.permission;
    // Re-evaluate source snapshots on a permission change without resetting their occurrence tracking.
    const announce = useCallback((category: NotificationCategory, candidates: NotificationCandidate[], scope?: string) => {
        if (permission !== 'unsupported') dispatcher?.announce(category, candidates, scope);
    }, [dispatcher, permission]);

    useEffect(() => {
        if (!enabled || !dispatcher || !deliveryPolicy) return;
        const release = () => { void dispatcher.releaseHeld(); };
        release();
        const timer = window.setInterval(release, summaryCheckMs);
        window.addEventListener('focus', release);
        return () => {
            window.clearInterval(timer);
            window.removeEventListener('focus', release);
        };
    }, [enabled, dispatcher, deliveryPolicy]);

    useLayoutEffect(() => {
        if (!workspaceId) return;
        const update = (event: StorageEvent) => {
            if (isNotificationPreferenceChange(workspaceId, event.key)) refresh();
        };
        window.addEventListener('storage', update);
        window.addEventListener('focus', refresh);
        return () => {
            window.removeEventListener('storage', update);
            window.removeEventListener('focus', refresh);
        };
    }, [workspaceId, refresh]);

    if (!workspaceId || !dispatcher || !browser) return null;
    return {
        ...browser,
        workspaceId,
        collectCandidates: browser.permission !== 'unsupported' && isOptedIn(workspaceId),
        heldRecordingFailed: heldFailures.has(workspaceId.toString()),
        deliveryPolicy,
        deliveryQuery,
        historyWriteFailed: failedWorkspaces.has(workspaceId.toString()),
        announce,
        sendTest: dispatcher.sendTest,
        enable: async () => {
            if (browserPermission() === 'unsupported') return;
            if (await Notification.requestPermission() === 'granted') setOptIn(workspaceId, true);
            refresh();
        },
        disable: () => {
            setOptIn(workspaceId, false);
            void clearHeldNotifications(workspaceId.toString());
            refresh();
        },
        setCategory: (category: NotificationCategory, enabled: boolean) => {
            setCategoryEnabled(workspaceId, category, enabled);
            refresh();
        },
    };
};
