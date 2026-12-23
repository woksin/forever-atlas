// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type RowDensity = 'standard' | 'compact' | 'relaxed';
export type MotionPreference = 'system' | 'on' | 'off';
export type ContrastPreference = 'standard' | 'high';
export type TimePreference = 'system' | 'hour24' | 'hour12';

/** Fixed text scale steps in percent; the server accepts exactly these. */
export const textScaleSteps: readonly number[] = [100, 125, 150, 175, 200];

/** The accessibility display preferences of the selected workspace. */
export interface DisplayPreferences {
    reducedMotion: MotionPreference;
    contrast: ContrastPreference;
    textScalePercent: number;
    timeFormat: TimePreference;
    rowDensity: RowDensity;
    /** When true, status chips also carry an icon so no state depends on colour alone. */
    chipIcons: boolean;
}

/** What the theme applies once the operating system settings have been taken into account. */
export interface ResolvedDisplay {
    reduceMotion: boolean;
    highContrast: boolean;
    textScale: number;
}

/** Used when no workspace is selected or it never set preferences: motion and time follow the OS; contrast follows the OS request. */
export const defaultDisplayPreferences: DisplayPreferences = {
    reducedMotion: 'system',
    contrast: 'standard',
    textScalePercent: 100,
    timeFormat: 'system',
    rowDensity: 'standard',
    chipIcons: false,
};

/**
 * Resolves preferences against the OS. Without a stored choice (`explicit` false) contrast follows the OS
 * `prefers-contrast: more` request; an explicit standard choice is respected.
 */
export const resolveDisplay = (preferences: DisplayPreferences, explicit: boolean, osReducedMotion: boolean, osMoreContrast: boolean): ResolvedDisplay => ({
    reduceMotion: preferences.reducedMotion === 'on' || (preferences.reducedMotion === 'system' && osReducedMotion),
    highContrast: preferences.contrast === 'high' || (!explicit && osMoreContrast),
    textScale: (textScaleSteps.includes(preferences.textScalePercent) ? preferences.textScalePercent : 100) / 100,
});

/** Formats a date and time with the chosen 24-hour or 12-hour clock in the given locale (the active app locale); system follows the browser clock. */
export const formatDateTime = (value: Date | string, timeFormat: TimePreference, locale: string | undefined): string =>
    new Intl.DateTimeFormat(locale, {
        dateStyle: 'medium',
        timeStyle: 'short',
        ...(timeFormat === 'system' ? {} : { hour12: timeFormat === 'hour12' }),
    }).format(new Date(value));
