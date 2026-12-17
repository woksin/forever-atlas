// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { DeliveryPolicy } from './Preferences/DeliveryPolicy';

export type TestNotificationOutcome =
    | 'sent'
    | 'held-by-quiet-hours'
    | 'permission-denied'
    | 'permission-not-asked'
    | 'unsupported'
    | 'not-turned-on'
    | 'rejected'
    | 'settings-unavailable';

export interface TestNotificationReport {
    outcome: TestNotificationOutcome;
    permission: NotificationPermission | 'unsupported';
    quietNow: boolean;
    groupingEnabled: boolean;
}

export interface TestNotificationState {
    permission: NotificationPermission | 'unsupported';
    optedIn: boolean;
    policy: DeliveryPolicy | undefined;
    /** Whether quiet hours apply right now, from isQuietTime with the workspace policy. */
    quietNow: boolean;
    /** Shows the notification the same way real ones are shown; returns false when the browser rejects it. */
    show: () => boolean;
}

/**
 * Applies the same gates as the dispatcher (permission, opt-in, quiet hours) and shows one notification only when a real one would be shown.
 * A single test notification is never grouped; the report only states whether grouping is on.
 */
export const diagnoseTestNotification = ({ permission, optedIn, policy, quietNow, show }: TestNotificationState): TestNotificationReport => {
    const report = (outcome: TestNotificationOutcome): TestNotificationReport =>
        ({ outcome, permission, quietNow, groupingEnabled: policy?.groupingEnabled ?? false });
    if (permission === 'unsupported') return report('unsupported');
    if (permission === 'denied') return report('permission-denied');
    if (permission === 'default') return report('permission-not-asked');
    if (!optedIn) return report('not-turned-on');
    if (!policy) return report('settings-unavailable');
    if (quietNow) return report('held-by-quiet-hours');
    return report(show() ? 'sent' : 'rejected');
};
