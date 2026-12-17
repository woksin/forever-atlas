// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { upgradedGoldDeadlineKey } from '../Goals/Notifications/goalAlertKeys';
import { NotificationCandidate } from './NotificationCandidate';
import { NotificationCategory } from './NotificationCategory';

const store = 'announced';
const heldKey = (workspaceId: string) => `held:${workspaceId}`;
let history: Promise<IDBDatabase> | undefined;

const openHistory = () => history ??= new Promise<IDBDatabase>((resolve, reject) => {
    const request = indexedDB.open('forever-atlas.notifications', 1);
    request.onupgradeneeded = () => request.result.createObjectStore(store);
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
});

const transact = async <T>(apply: (entries: IDBObjectStore, completeWith: (result: T) => void) => void): Promise<T | undefined> => {
    try {
        const database = await openHistory();
        return await new Promise<T | undefined>(resolve => {
            let result: T | undefined;
            const transaction = database.transaction(store, 'readwrite');
            transaction.oncomplete = () => resolve(result);
            transaction.onabort = () => resolve(undefined);
            apply(transaction.objectStore(store), value => { result = value; });
        });
    } catch {
        // Do not send if deduplication storage is unavailable.
        return undefined;
    }
};

/** Existing Agenda gold warnings were stored under the goal's deadline occurrence. */
const withoutLegacyGoldDeadlines = (entries: IDBObjectStore, category: NotificationCategory, keys: string[],
    proceed: (keys: string[]) => void) => {
    const lookups = category === NotificationCategory.Agenda ? keys.flatMap(key => {
        const [workspaceId, , candidate] = JSON.parse(key) as [string, string, string];
        const match = /^(gold-goal:[^:]+):deadline-soon$/.exec(candidate);
        if (!match) return [];
        const prefix = JSON.stringify([workspaceId, category, match[1]]).slice(0, -2) + '@';
        return [{ key, range: IDBKeyRange.bound(prefix, `${prefix}\uffff`) }];
    }) : [];
    if (!lookups.length) {
        proceed(keys);
        return;
    }

    const legacyClaims = new Set<string>();
    let pending = lookups.length;
    for (const { key, range } of lookups) {
        const request = entries.getKey(range);
        request.onsuccess = () => {
            if (request.result !== undefined) legacyClaims.add(key);
            if (--pending === 0) proceed(keys.filter(key => !legacyClaims.has(key)));
        };
    }
};

export const notificationHistoryKey = (workspaceId: string, category: NotificationCategory, key: string) =>
    JSON.stringify([workspaceId, category, key]);

/** An early check for sources with expensive reads; the dispatch claim still decides across tabs. */
export const isNotificationClaimed = async (workspaceId: string, category: NotificationCategory, key: string) =>
    (await transact<boolean>((entries, completeWith) => {
        const request = entries.getKey(notificationHistoryKey(workspaceId, category, key));
        request.onsuccess = () => completeWith(request.result !== undefined);
    })) !== false;

/** Claim a whole dispatch window atomically so concurrent tabs cannot split it into smaller duplicate batches. */
export const claimNotifications = (workspaceId: string, category: NotificationCategory, keys: string[], shouldHold: () => boolean) =>
    transact<{ claimed: Set<string>; held: boolean }>((entries, completeWith) => {
        withoutLegacyGoldDeadlines(entries, category, keys, eligibleKeys => {
            const claimed = new Set<string>();
            for (const key of eligibleKeys) {
                const request = entries.add(true, key);
                request.onsuccess = () => claimed.add(key);
                request.onerror = event => {
                    // An already claimed key does not invalidate the rest of the batch.
                    if (request.error?.name === 'ConstraintError') event.preventDefault();
                };
            }
            const bucket = heldKey(workspaceId);
            const request = entries.get(bucket);
            request.onsuccess = () => {
                const held = claimed.size > 0 && shouldHold();
                if (held) incrementHeld(entries, bucket, category, claimed.size, request.result ?? {});
                completeWith({ claimed, held });
            };
        });
    });

type OpportunityBudget = { day: string; markets: Record<string, number>; cooldowns: Record<string, number> };
const heldOpportunityKey = (workspaceId: string) => `held-opportunities:${workspaceId}`;
const opportunityRateKey = (workspaceId: string) => `opportunity-rate:${workspaceId}`;
const dailyPerMarket = 3; // ADR 0241 / RiskGates.DefaultDailyAlertsPerMarket.
const itemCooldownMs = 15 * 60 * 1000;
const opportunityIsCurrent = (candidate: NotificationCandidate) => (candidate.validUntil ?? 0) > Date.now();

/** Keep the cap and the normal cross-tab deduplication in the same IndexedDB transaction. */
export const claimOpportunityNotifications = (workspaceId: string, candidates: [string, NotificationCandidate][], shouldHold: () => boolean) =>
    transact<{ claimed: Set<string>; held: boolean }>((entries, completeWith) => {
        const bucket = opportunityRateKey(workspaceId);
        const request = entries.get(bucket);
        request.onsuccess = () => {
            const day = new Date().toISOString().slice(0, 10);
            const last = request.result as OpportunityBudget | undefined;
            const markets = new Map(Object.entries(last?.day === day ? last.markets : {}));
            const cooldowns = new Map(Object.entries(last?.cooldowns ?? {}).filter(([, expiry]) => expiry > Date.now()));
            const claimed = new Set<string>();
            const expiries: number[] = [];
            const next = (index: number) => {
                const row = candidates[index];
                if (!row) {
                    entries.put({ day, markets: Object.fromEntries(markets), cooldowns: Object.fromEntries(cooldowns) }, bucket);
                    const held = claimed.size > 0 && shouldHold();
                    if (held) appendHeldOpportunities(entries, workspaceId, expiries);
                    completeWith({ claimed, held });
                    return;
                }
                const [key, candidate] = row;
                const opportunity = candidate.opportunity;
                if (!opportunity || !opportunityIsCurrent(candidate)) {
                    next(index + 1);
                    return;
                }
                const market = opportunity.marketKey;
                const usage = markets.get(market) ?? 0;
                const item = JSON.stringify([market, opportunity.itemId]);
                if (usage >= dailyPerMarket || (cooldowns.get(item) ?? 0) > Date.now()) {
                    next(index + 1);
                    return;
                }
                const add = entries.add(true, key);
                add.onsuccess = () => {
                    if (opportunityIsCurrent(candidate)) {
                        claimed.add(key);
                        markets.set(market, usage + 1);
                        cooldowns.set(item, Date.now() + itemCooldownMs);
                        expiries.push(candidate.validUntil!);
                    }
                    next(index + 1);
                };
                add.onerror = event => {
                    if (add.error?.name !== 'ConstraintError') return;
                    event.preventDefault();
                    next(index + 1);
                };
            };
            next(0);
        };
    });

const appendHeldOpportunities = (entries: IDBObjectStore, workspaceId: string, expiries: number[]) => {
    const key = heldOpportunityKey(workspaceId);
    const request = entries.get(key);
    request.onsuccess = () => {
        const now = Date.now();
        entries.put([...((request.result as number[] | undefined) ?? []), ...expiries].filter(expiry => expiry > now), key);
    };
};

export const holdOpportunityNotifications = (workspaceId: string, candidates: [string, NotificationCandidate][]) =>
    transact<never>(entries => appendHeldOpportunities(entries, workspaceId,
        candidates.filter(([, candidate]) => opportunityIsCurrent(candidate)).map(([, candidate]) => candidate.validUntil!)));

const incrementHeld = (entries: IDBObjectStore, bucket: string, category: NotificationCategory, count: number,
    counts: Partial<Record<NotificationCategory, number>>) => {
    entries.put({ ...counts, [category]: (counts[category] ?? 0) + count }, bucket);
};

/** Quiet hours can start between the IndexedDB decision and the desktop delivery. */
export const holdNotifications = (workspaceId: string, category: NotificationCategory, count: number) =>
    transact<never>(entries => {
        const bucket = heldKey(workspaceId);
        const request = entries.get(bucket);
        request.onsuccess = () => incrementHeld(entries, bucket, category, count, request.result ?? {});
    });

/** Consume every category for the workspace together, exactly once across tabs. */
export const takeHeldNotifications = (workspaceId: string, canTake: () => boolean) =>
    transact<Partial<Record<NotificationCategory, number>>>((entries, completeWith) => {
        const key = heldKey(workspaceId);
        const request = entries.get(key);
        request.onsuccess = () => {
            const opportunities = entries.get(heldOpportunityKey(workspaceId));
            opportunities.onsuccess = () => {
                if (!canTake() || (!request.result && !opportunities.result)) return;
                const now = Date.now();
                entries.delete(key);
                entries.delete(heldOpportunityKey(workspaceId));
                completeWith({ ...request.result, [NotificationCategory.Opportunities]:
                    (opportunities.result as number[] | undefined)?.filter(expiry => expiry > now).length ?? 0 });
            };
        };
    });

export const clearHeldNotifications = (workspaceId: string) =>
    transact<never>(entries => {
        entries.delete(heldKey(workspaceId));
        entries.delete(heldOpportunityKey(workspaceId));
    });

export const readLegacyAgendaHistory = (workspaceId: string): Set<string> => {
    try {
        const stored: unknown = JSON.parse(sessionStorage.getItem(`forever-atlas.agenda.announced.${workspaceId}`) ?? '[]');
        const keys = Array.isArray(stored) ? stored.filter((key): key is string => typeof key === 'string') : [];
        return new Set(keys.map(key => upgradedGoldDeadlineKey(key) ?? key));
    } catch {
        return new Set();
    }
};
