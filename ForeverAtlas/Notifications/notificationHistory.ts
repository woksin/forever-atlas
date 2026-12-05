// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const store = 'announced';
let history: Promise<IDBDatabase> | undefined;

const openHistory = () => history ??= new Promise<IDBDatabase>((resolve, reject) => {
    const request = indexedDB.open('forever-atlas.notifications', 1);
    request.onupgradeneeded = () => request.result.createObjectStore(store);
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
});

/** An atomic insert prevents duplicate delivery even if several tabs receive the same query update. */
export const claimNotification = async (key: string): Promise<boolean> => {
    try {
        const database = await openHistory();
        return await new Promise<boolean>(resolve => {
            const transaction = database.transaction(store, 'readwrite');
            transaction.oncomplete = () => resolve(true);
            transaction.onabort = () => resolve(false);
            transaction.objectStore(store).add(true, key);
        });
    } catch {
        // Do not send if deduplication storage is unavailable.
        return false;
    }
};

export const readLegacyAgendaHistory = (workspaceId: string): Set<string> => {
    try {
        const stored: unknown = JSON.parse(sessionStorage.getItem(`forever-atlas.agenda.announced.${workspaceId}`) ?? '[]');
        return new Set(Array.isArray(stored) ? stored.filter((key): key is string => typeof key === 'string') : []);
    } catch {
        return new Set();
    }
};
