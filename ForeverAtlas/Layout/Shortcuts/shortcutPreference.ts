// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSyncExternalStore } from 'react';

const storageKey = 'forever-atlas.character-shortcuts';
const readPreference = () => {
    try {
        return window.localStorage.getItem(storageKey) !== 'off';
    } catch {
        return true;
    }
};

let enabled = readPreference();
const listeners = new Set<() => void>();

const subscribe = (listener: () => void) => {
    listeners.add(listener);
    return () => { listeners.delete(listener); };
};

export const setCharacterShortcuts = (next: boolean) => {
    enabled = next;
    try {
        window.localStorage.setItem(storageKey, next ? 'on' : 'off');
    } catch {
        // The setting still applies to this tab when browser storage is unavailable.
    }
    listeners.forEach(listener => listener());
};

export const useCharacterShortcuts = () => useSyncExternalStore(subscribe, () => enabled, () => true);
