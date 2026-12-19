// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import type { HoldReason } from './AlertDelivery/Recording/HeldAlertRecorder';
import { type DeliveryText, showCategoryGroup, showDesktopNotification, showQuietSummary } from './Delivery/deliveryMessages';
import { isQuietTime } from './Delivery/isQuietTime';
import { diagnoseTestNotification, type TestNotificationReport } from './Delivery/testNotification';
import { type DeliveryPolicy, groupingThreshold } from './Delivery/Preferences/DeliveryPolicy';
import { calmAlertAllowance } from '../Today/Calm/calmToday';
import { calmSentToday, readCalmPreference, recordCalmSent } from '../Today/Calm/calmTodayPreferences';
import type { NotificationCandidate } from './NotificationCandidate';
import { NotificationCategory } from './NotificationCategory';
import { browserPermission, isCategoryEnabled, isOptedIn } from './browserNotificationPreferences';
import { claimNotifications, claimOpportunityNotifications, holdNotifications, holdOpportunityNotifications, isNotificationClaimed, notificationHistoryKey, readLegacyAgendaHistory, takeHeldNotifications } from './notificationHistory';

type QueuedNotification = NotificationCandidate & { queueScope: string | undefined };

export const notificationWorkspaceId = (workspace?: { isDemo: boolean; id: Guid } | null) =>
    workspace?.isDemo === false ? workspace.id.toString() : undefined;

const dispatchWindowMs = 250;
const isCurrent = (candidate: NotificationCandidate) => candidate.opportunity
    ? Date.now() < (candidate.validUntil ?? 0) : Date.now() <= (candidate.validUntil ?? Infinity);
const activeCandidates = (batch: Map<string, NotificationCandidate>) => [...batch].filter(([, candidate]) => isCurrent(candidate));

const dropQueueScope = (batch: Map<string, QueuedNotification>, queueScope?: string) => {
    if (queueScope === undefined) return;
    for (const [key, candidate] of batch) {
        if (candidate.queueScope === queueScope) batch.delete(key);
    }
};

export const createDispatcher = (workspaceId: Guid, settings: {
    policy: () => DeliveryPolicy | undefined;
    text: () => DeliveryText;
    navigate: (path: string) => void;
    record: (workspaceId: Guid, category: NotificationCategory, candidate: NotificationCandidate, firedAt: Date) => void;
    recordHeld: (workspaceId: Guid, category: NotificationCategory, candidate: NotificationCandidate, reason: HoldReason, at: Date) => void;
}) => {
    const id = workspaceId.toString();
    const legacyAgendaHistory = readLegacyAgendaHistory(id);
    const attempted = new Set<string>();
    const queued = new Map<NotificationCategory, Map<string, QueuedNotification>>();
    let timer: number | undefined;

    const policyFor = (category?: NotificationCategory) => browserPermission() !== 'unsupported' && isOptedIn(workspaceId) &&
        (!category || isCategoryEnabled(workspaceId, category)) ? settings.policy() : undefined;
    const hasPermission = () => browserPermission() === 'granted';
    const isQuiet = (category?: NotificationCategory) => {
        const policy = policyFor(category);
        return hasPermission() && policy !== undefined && isQuietTime(policy, new Date());
    };

    const recordPermissionBlock = async (category: NotificationCategory, active: [string, NotificationCandidate][]) => {
        const at = new Date();
        for (const [key, candidate] of active) {
            // A block is not a delivery claim: it must not prevent the candidate from being shown after permission returns.
            if (await isNotificationClaimed(id, category, candidate.key)) attempted.add(key);
            else if (policyFor(category) && !hasPermission() && isCurrent(candidate)) {
                settings.recordHeld(workspaceId, category, candidate, 'permission-blocked', at);
            }
        }
    };

    const deliver = (category: NotificationCategory, current: [string, NotificationCandidate][], policy: DeliveryPolicy,
        record: (candidate: NotificationCandidate) => void) => {
        if (policy.groupingEnabled && current.length > groupingThreshold) {
            const shown = showCategoryGroup(category, current.length, current[0][0], {
                workspaceId: id, text: settings.text(), navigate: settings.navigate,
            });
            if (shown) current.forEach(([, candidate]) => record(candidate));
            return;
        }
        for (const [key, candidate] of current) {
            const path = candidate.openPath;
            if (showDesktopNotification(candidate.title, candidate.body, key, path ? () => settings.navigate(path) : undefined)) record(candidate);
        }
    };

    const settleClaims = async (category: NotificationCategory, claimed: [string, NotificationCandidate][], heldAtClaim: boolean) => {
        const at = new Date();
        const record = (candidate: NotificationCandidate) => settings.record(workspaceId, category, candidate, at);
        const recordQuiet = (rows: [string, NotificationCandidate][]) => {
            const active = category === NotificationCategory.Opportunities ? rows.filter(([, candidate]) => isCurrent(candidate)) : rows;
            for (const [, candidate] of active) {
                // Keep the original Alert History entry (including its character) as well as the delivery outcome.
                record(candidate);
                settings.recordHeld(workspaceId, category, candidate, 'quiet-hours', at);
            }
        };
        if (heldAtClaim) {
            // The claim already put these candidates in the quiet-hours summary bucket.
            recordQuiet(claimed);
            return;
        }
        const policy = policyFor(category);
        const current = claimed.filter(([, candidate]) => isCurrent(candidate));
        if (!policy || !current.length) return;
        if (!hasPermission()) {
            current.forEach(([, candidate]) => settings.recordHeld(workspaceId, category, candidate, 'permission-blocked', at));
            return;
        }
        if (isQuietTime(policy, at)) {
            if (category === NotificationCategory.Opportunities) await holdOpportunityNotifications(id, current);
            else await holdNotifications(id, category, current.length);
            recordQuiet(current);
            return;
        }
        deliver(category, current, policy, record);
    };

    const dispatch = async (category: NotificationCategory, batch: Map<string, NotificationCandidate>) => {
        if (!policyFor(category)) return;
        const active = activeCandidates(batch);
        if (!active.length) return;
        if (!hasPermission()) return recordPermissionBlock(category, active);
        const result = category === NotificationCategory.Opportunities
            ? await claimOpportunityNotifications(id, active, () => isQuiet(category))
            : await claimNotifications(id, category, active.map(([key]) => key), () => isQuiet(category));
        if (result?.claimed.size) await settleClaims(category, active.filter(([key]) => result.claimed.has(key)), result.held);
    };

    const chargeAttempts = (batch: Map<string, NotificationCandidate>) => {
        if (!hasPermission()) return;
        for (const key of batch.keys()) attempted.add(key);
        if (readCalmPreference().enabled) recordCalmSent(batch.size);
    };

    const flush = () => {
        timer = undefined;
        for (const [category, batch] of queued) {
            if (!policyFor(category)) continue;
            chargeAttempts(batch);
            void dispatch(category, batch);
        }
        queued.clear();
    };

    // A scoped announcement replaces the source's pending snapshot, including when it becomes empty.
    const announce = (category: NotificationCategory, candidates: NotificationCandidate[], queueScope?: string) => {
        const batch = queued.get(category) ?? new Map<string, QueuedNotification>();
        dropQueueScope(batch, queueScope);
        if (!policyFor(category)) return;
        const pending = [...queued.values()].reduce((total, other) => total + other.size, 0);
        const calmAllowed = readCalmPreference().enabled
            ? new Set(calmAlertAllowance(candidates.filter(candidate => !attempted.has(notificationHistoryKey(id, category, candidate.key))).map(candidate => candidate.key), calmSentToday() + pending))
            : undefined;
        for (const candidate of candidates) {
            // Calm Today mode: only the player's own reminders notify, up to the day's cap. Everything else stays visible in the app.
            if (calmAllowed && !calmAllowed.has(candidate.key)) continue;
            if (category === NotificationCategory.Agenda && legacyAgendaHistory.has(candidate.key)) continue;
            const key = notificationHistoryKey(id, category, candidate.key);
            if (!attempted.has(key) && isCurrent(candidate)) batch.set(key, { ...candidate, queueScope });
        }
        if (!batch.size) return;
        queued.set(category, batch);
        timer ??= window.setTimeout(flush, dispatchWindowMs);
    };

    const releaseHeld = async () => {
        const canRelease = () => hasPermission() && policyFor() !== undefined && !isQuiet();
        if (!canRelease()) return;
        const counts = await takeHeldNotifications(id, canRelease);
        if (!counts || !canRelease()) return;
        const count = Object.values(NotificationCategory).reduce((total, category) =>
            total + (isCategoryEnabled(workspaceId, category) ? counts[category] ?? 0 : 0), 0);
        if (count) showQuietSummary(id, count, settings.text(), settings.navigate);
    };

    // Same gates and the same desktop notification call as a real alert; nothing is recorded in Alert history.
    const sendTest = (): TestNotificationReport => diagnoseTestNotification({
        permission: browserPermission(),
        optedIn: isOptedIn(workspaceId),
        policy: settings.policy(),
        quietNow: (() => { const policy = settings.policy(); return policy !== undefined && isQuietTime(policy, new Date()); })(),
        show: () => showDesktopNotification(settings.text().testTitle, settings.text().testBody, `test:${id}`),
    });

    return { announce, releaseHeld, sendTest };
};
