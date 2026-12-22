// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { SplitDocument } from './SplitDocument';
import { fitsSplitsText, validateSplits } from './splitsFile.ts';

export const maxFriends = 3;
const keyFor = (workspaceId: string) => `forever-atlas.friend-splits.${workspaceId}`;
// Re-encoding a valid file can expand numeric literals (3e7 becomes 30000000).
// Allow up to 64 KiB per document: more than the canonical JSON for all 1000 allowed levels.
const maxStorageBytes = maxFriends * 64 * 1024;

export const readFriendSplits = (workspaceId: string, storage?: Pick<Storage, 'getItem'>): SplitDocument[] => {
    try {
        const raw = (storage ?? localStorage).getItem(keyFor(workspaceId));
        if (!raw || !fitsSplitsText(raw, maxStorageBytes)) return [];
        const stored: unknown = JSON.parse(raw);
        if (!Array.isArray(stored) || stored.length > maxFriends) return [];
        return stored.flatMap(entry => {
            const friend = validateSplits(entry);
            return friend ? [friend] : [];
        });
    } catch {
        return [];
    }
};

export const writeFriendSplits = (workspaceId: string, friends: readonly SplitDocument[], storage?: Pick<Storage, 'setItem' | 'removeItem'>) => {
    if (friends.length > maxFriends) return false;
    try {
        const browser = storage ?? localStorage;
        const key = keyFor(workspaceId);
        if (friends.length === 0) browser.removeItem(key);
        else browser.setItem(key, JSON.stringify(friends));
        return true;
    } catch {
        return false;
    }
};
