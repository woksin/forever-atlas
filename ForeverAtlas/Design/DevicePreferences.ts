// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type RowDensity = 'standard' | 'compact' | 'relaxed';

/** Display preferences kept on this device only (localStorage); they never reach the server or an event. */
export interface DevicePreferences {
    rowDensity: RowDensity;
    /** When true, status chips also carry an icon so no state depends on colour alone. */
    chipIcons: boolean;
}

/** The unchanged appearance, used when nothing is stored or the stored value is unreadable. */
export const defaultDevicePreferences: DevicePreferences = { rowDensity: 'standard', chipIcons: false };

export const rowDensities: readonly RowDensity[] = ['standard', 'compact', 'relaxed'];

const storageKey = 'forever-atlas.device-display';

export const readDevicePreferences = (): DevicePreferences => {
    try {
        const raw = window.localStorage.getItem(storageKey);
        if (!raw) return defaultDevicePreferences;
        const parsed = JSON.parse(raw) as Partial<DevicePreferences> | null;
        return {
            rowDensity: rowDensities.includes(parsed?.rowDensity as RowDensity) ? parsed!.rowDensity as RowDensity : defaultDevicePreferences.rowDensity,
            chipIcons: parsed?.chipIcons === true,
        };
    } catch {
        return defaultDevicePreferences;
    }
};

export const writeDevicePreferences = (preferences: DevicePreferences): void => {
    try {
        window.localStorage.setItem(storageKey, JSON.stringify(preferences));
    } catch {
        // Storage can be unavailable (private mode); the choice then lasts for the session only.
    }
};
