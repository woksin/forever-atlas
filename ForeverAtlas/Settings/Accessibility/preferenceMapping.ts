// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ContrastLevel } from './ContrastLevel';
import { ReducedMotion } from './ReducedMotion';
import { TimeFormat } from './TimeFormat';
import { RowDensity } from './RowDensity';
import type { AccessibilityPreferences } from './Preferences/Preferences';
import type { ContrastPreference, DisplayPreferences, MotionPreference, RowDensity as Density, TimePreference } from '../../Design/DisplayPreferences';

export const motionFromServer: Record<ReducedMotion, MotionPreference> = {
    [ReducedMotion.system]: 'system',
    [ReducedMotion.on]: 'on',
    [ReducedMotion.off]: 'off',
};

export const contrastFromServer: Record<ContrastLevel, ContrastPreference> = {
    [ContrastLevel.standard]: 'standard',
    [ContrastLevel.high]: 'high',
};

export const timeFromServer: Record<TimeFormat, TimePreference> = {
    [TimeFormat.system]: 'system',
    [TimeFormat.hour24]: 'hour24',
    [TimeFormat.hour12]: 'hour12',
};

export const motionToServer: Record<MotionPreference, ReducedMotion> = {
    system: ReducedMotion.system, on: ReducedMotion.on, off: ReducedMotion.off,
};

export const contrastToServer: Record<ContrastPreference, ContrastLevel> = {
    standard: ContrastLevel.standard, high: ContrastLevel.high,
};

export const timeToServer: Record<TimePreference, TimeFormat> = {
    system: TimeFormat.system, hour24: TimeFormat.hour24, hour12: TimeFormat.hour12,
};

const densityFromServer: Record<RowDensity, Density> = {
    [RowDensity.standard]: 'standard',
    [RowDensity.compact]: 'compact',
    [RowDensity.relaxed]: 'relaxed',
};

export const densityToServer: Record<Density, RowDensity> = {
    standard: RowDensity.standard, compact: RowDensity.compact, relaxed: RowDensity.relaxed,
};

export const displayFromServer = (stored: AccessibilityPreferences): DisplayPreferences => ({
    reducedMotion: motionFromServer[stored.reducedMotion],
    contrast: contrastFromServer[stored.contrast],
    textScalePercent: stored.textScalePercent,
    timeFormat: timeFromServer[stored.timeFormat],
    rowDensity: densityFromServer[stored.rowDensity ?? RowDensity.standard],
    chipIcons: stored.chipIcons ?? false,
});
