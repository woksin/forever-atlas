// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSyncExternalStore } from 'react';

export type ReleaseChannelPreference = 'stable' | 'beta';
export const defaultReleaseChannel: ReleaseChannelPreference = 'stable';
const storageKey = 'forever-atlas.release-channel';

const readPreference = (): ReleaseChannelPreference => {
    try {
        return window.localStorage.getItem(storageKey) === 'beta' ? 'beta' : defaultReleaseChannel;
    } catch {
        return defaultReleaseChannel;
    }
};

let channel = readPreference();
const listeners = new Set<() => void>();

const subscribe = (listener: () => void) => {
    listeners.add(listener);
    return () => { listeners.delete(listener); };
};

export const setReleaseChannel = (next: ReleaseChannelPreference) => {
    channel = next;
    try {
        if (next === defaultReleaseChannel) window.localStorage.removeItem(storageKey);
        else window.localStorage.setItem(storageKey, next);
    } catch {
        // The setting still applies to this tab when browser storage is unavailable.
    }
    listeners.forEach(listener => listener());
};

export const useReleaseChannel = () => useSyncExternalStore<ReleaseChannelPreference>(subscribe, () => channel, () => defaultReleaseChannel);
