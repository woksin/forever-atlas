// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSyncExternalStore } from 'react';
import { clampCalmLimit, defaultCalmLimit } from './calmToday';

const enabledKey = 'forever-atlas.calm-today';
const limitKey = 'forever-atlas.calm-today.limit';
const sentKey = 'forever-atlas.calm-today.sent';

const read = (key: string) => {
    try {
        return window.localStorage.getItem(key);
    } catch {
        return null;
    }
};

const write = (key: string, value: string) => {
    try {
        window.localStorage.setItem(key, value);
    } catch {
        // The choice then lasts for this tab only.
    }
};

export interface CalmPreference { enabled: boolean; limit: number }

let current: CalmPreference = { enabled: read(enabledKey) === 'on', limit: clampCalmLimit(Number(read(limitKey) ?? defaultCalmLimit)) };
const listeners = new Set<() => void>();

const subscribe = (listener: () => void) => {
    listeners.add(listener);
    return () => { listeners.delete(listener); };
};

const update = (next: CalmPreference) => {
    current = next;
    write(enabledKey, next.enabled ? 'on' : 'off');
    write(limitKey, String(next.limit));
    listeners.forEach(listener => listener());
};

export const readCalmPreference = () => current;
export const setCalmEnabled = (enabled: boolean) => update({ ...current, enabled });
export const setCalmLimit = (limit: number) => update({ ...current, limit: clampCalmLimit(limit) });
export const useCalmPreference = () => useSyncExternalStore(subscribe, readCalmPreference, () => ({ enabled: false, limit: defaultCalmLimit }));

const dayOf = (now: Date) => now.toLocaleDateString('en-CA');

/** How many notifications calm mode has let through on this device today. */
export const calmSentToday = (now: Date = new Date()) => {
    try {
        const saved = JSON.parse(read(sentKey) ?? 'null') as { day?: string; count?: number } | null;
        return saved?.day === dayOf(now) && Number.isInteger(saved.count) ? saved.count! : 0;
    } catch {
        return 0;
    }
};

export const recordCalmSent = (count: number, now: Date = new Date()) =>
    write(sentKey, JSON.stringify({ day: dayOf(now), count: calmSentToday(now) + count }));
