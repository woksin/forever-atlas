// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SplitDocument } from './SplitDocument';
import type { StoredFriendSplit } from './StoredFriendSplit';
import { fitsSplitsText, validateSplits } from './splitsFile.ts';

export const maxFriends = 3;
export const friendSplitsKey = (workspaceId: string) => `forever-atlas.friend-splits.${workspaceId}`;
// Re-encoding a valid file can expand numeric literals (3e7 becomes 30000000).
// Allow up to 64 KiB per document: more than the canonical JSON for all 1000 allowed levels.
const maxStorageBytes = maxFriends * 64 * 1024;
const storedId = /^(?:[0-9a-f]{32}|legacy-[0-2])$/;
const newId = () => Array.from(crypto.getRandomValues(new Uint32Array(4)), part => part.toString(16).padStart(8, '0')).join('');

const hasEntryFields = (fields: string[]) => fields.length === 2 && fields.includes('id') && fields.includes('splits');

const readIdentifiedEntry = (entry: unknown): StoredFriendSplit | undefined => {
    if (entry === null || typeof entry !== 'object') return undefined;
    if (!hasEntryFields(Object.keys(entry))) return undefined;
    const { id, splits: raw } = entry as Record<string, unknown>;
    if (typeof id !== 'string' || !storedId.test(id)) return undefined;
    const splits = validateSplits(raw);
    return splits && { id, splits };
};

const readEntry = (entry: unknown, index: number) => {
    // Older versions saved the bare documents. Keep their identities when first writing the new form.
    const splits = validateSplits(entry);
    return splits ? { id: `legacy-${index}`, splits } : readIdentifiedEntry(entry);
};

const ready = (friends: StoredFriendSplit[] = []) => ({ kind: 'ready' as const, friends });
const unreadable = (friends: StoredFriendSplit[] = []) => ({ kind: 'storageUnreadable' as const, friends });

export const readFriendSplits = (workspaceId: string, storage?: Pick<Storage, 'getItem'>) => {
    try {
        const raw = (storage ?? localStorage).getItem(friendSplitsKey(workspaceId));
        if (raw === null) return ready();
        if (!fitsSplitsText(raw, maxStorageBytes)) return unreadable();
        const stored: unknown = JSON.parse(raw);
        if (!Array.isArray(stored) || stored.length > maxFriends) return unreadable();
        const entries = new Map<string, StoredFriendSplit>();
        stored.forEach((entry: unknown, index: number) => {
            const friend = readEntry(entry, index);
            if (friend && !entries.has(friend.id)) entries.set(friend.id, friend);
        });
        const friends = [...entries.values()];
        return friends.length === stored.length ? ready(friends) : unreadable(friends);
    } catch {
        return unreadable();
    }
};

export const clearFriendSplits = (workspaceId: string, storage?: Pick<Storage, 'removeItem'>) => {
    try {
        (storage ?? localStorage).removeItem(friendSplitsKey(workspaceId));
        return true;
    } catch {
        return false;
    }
};

const save = (workspaceId: string, friends: StoredFriendSplit[], storage?: Pick<Storage, 'setItem' | 'removeItem'>) => {
    if (friends.length === 0) return clearFriendSplits(workspaceId, storage);
    try {
        (storage ?? localStorage).setItem(friendSplitsKey(workspaceId), JSON.stringify(friends));
        return true;
    } catch {
        return false;
    }
};

export const updateFriendSplits = (
    workspaceId: string,
    change: { add: SplitDocument } | { remove: string },
    storage?: Pick<Storage, 'getItem' | 'setItem' | 'removeItem'>,
) => {
    const current = readFriendSplits(workspaceId, storage);
    if (current.kind === 'storageUnreadable') return current;
    const { friends } = current;
    if ('add' in change) {
        if (friends.length >= maxFriends) return { kind: 'friendLimit' as const, friends };
        const next = [...friends, { id: newId(), splits: change.add }];
        return save(workspaceId, next, storage) ? { kind: 'imported' as const, friends: next } : { kind: 'storageFailed' as const, friends };
    }
    const index = friends.findIndex(friend => friend.id === change.remove);
    if (index < 0) return { kind: 'alreadyRemoved' as const, friends };
    const next = friends.filter(friend => friend.id !== change.remove);
    const nextId = friends[index + 1]?.id;
    return save(workspaceId, next, storage) ? { kind: 'removed' as const, friends: next, nextId } : { kind: 'storageFailed' as const, friends };
};
