// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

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

/** Claim a whole dispatch window atomically so concurrent tabs cannot split it into smaller duplicate batches. */
export const claimNotifications = (workspaceId: string, category: NotificationCategory, keys: string[], shouldHold: () => boolean) =>
    transact<{ claimed: Set<string>; held: boolean }>((entries, completeWith) => {
        const claimed = new Set<string>();
        for (const key of keys) {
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
            if (!request.result || !canTake()) return;
            entries.delete(key);
            completeWith(request.result);
        };
    });

export const clearHeldNotifications = (workspaceId: string) =>
    transact<never>(entries => { entries.delete(heldKey(workspaceId)); });

export const readLegacyAgendaHistory = (workspaceId: string): Set<string> => {
    try {
        const stored: unknown = JSON.parse(sessionStorage.getItem(`forever-atlas.agenda.announced.${workspaceId}`) ?? '[]');
        return new Set(Array.isArray(stored) ? stored.filter((key): key is string => typeof key === 'string') : []);
    } catch {
        return new Set();
    }
};
