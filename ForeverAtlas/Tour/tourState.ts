// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Tour choices kept on this device only (localStorage); they never reach the server or an event. */
export interface TourPreferences {
    /** The first-run offer has been shown once. */
    offered: boolean;
    /** "Don't show again": no automatic offer. The tour can still be started from Settings. */
    dismissed: boolean;
}

const storageKey = 'forever-atlas.tour';

export const readTourPreferences = (): TourPreferences => {
    try {
        const parsed = JSON.parse(window.localStorage.getItem(storageKey) ?? 'null') as Partial<TourPreferences> | null;
        return { offered: parsed?.offered === true, dismissed: parsed?.dismissed === true };
    } catch {
        return { offered: false, dismissed: false };
    }
};

export const writeTourPreferences = (preferences: TourPreferences): void => {
    try {
        window.localStorage.setItem(storageKey, JSON.stringify(preferences));
    } catch {
        // Storage can be unavailable (private mode); the choice then lasts for the session only.
    }
};

/** Query parameter that starts the tour (from Settings). */
export const tourStartParameter = 'tour';

export const tourSteps = [
    { key: 'import', path: '/settings#import-atlas' },
    { key: 'today', path: '/today' },
    { key: 'agenda', path: '/agenda' },
    { key: 'inventory', path: '/inventory' },
    { key: 'market', path: '/market' },
] as const;

export type TourStepKey = typeof tourSteps[number]['key'];
