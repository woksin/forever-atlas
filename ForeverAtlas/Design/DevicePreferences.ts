// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { type DisplayPreferences, type RowDensity, textScaleSteps } from './DisplayPreferences';

export const rowDensities: readonly RowDensity[] = ['standard', 'compact', 'relaxed'];

export const deviceDisplayStorageKey = 'forever-atlas.device-display';

/** Earlier versions stored only density and chip icons; keep those as partial device overrides. */
export const readDevicePreferences = (): Partial<DisplayPreferences> | undefined => {
    try {
        const parsed = JSON.parse(window.localStorage.getItem(deviceDisplayStorageKey) ?? 'null') as Partial<DisplayPreferences> | null;
        if (!parsed) return undefined;
        const preferences: Partial<DisplayPreferences> = {};
        if (parsed.rowDensity && rowDensities.includes(parsed.rowDensity)) preferences.rowDensity = parsed.rowDensity;
        if (typeof parsed.chipIcons === 'boolean') preferences.chipIcons = parsed.chipIcons;
        if (parsed.reducedMotion === 'system' || parsed.reducedMotion === 'on' || parsed.reducedMotion === 'off') preferences.reducedMotion = parsed.reducedMotion;
        if (parsed.contrast === 'standard' || parsed.contrast === 'high') preferences.contrast = parsed.contrast;
        if (parsed.textScalePercent !== undefined && textScaleSteps.includes(parsed.textScalePercent)) preferences.textScalePercent = parsed.textScalePercent;
        if (parsed.timeFormat === 'system' || parsed.timeFormat === 'hour12' || parsed.timeFormat === 'hour24') preferences.timeFormat = parsed.timeFormat;
        return Object.keys(preferences).length ? preferences : undefined;
    } catch {
        return undefined;
    }
};

export const writeDevicePreferences = (preferences: Partial<DisplayPreferences> | undefined): void => {
    try {
        if (preferences) window.localStorage.setItem(deviceDisplayStorageKey, JSON.stringify(preferences));
        else window.localStorage.removeItem(deviceDisplayStorageKey);
    } catch {
        // Storage can be unavailable (private mode); the choice then lasts for the session only.
    }
};
