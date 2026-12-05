// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const goalAlertKey = (goalKey: string, condition: 'deadline-soon' | 'observed-reached' | 'deadline-passed') => `${goalKey}:${condition}`;

/** The old Agenda gold warning keyed the occurrence by deadline rather than by goal. */
export const upgradedGoldDeadlineKey = (key: string): string | undefined => {
    const match = /^(gold-goal:[^@]+)@-?\d+$/.exec(key);
    return match ? goalAlertKey(match[1], 'deadline-soon') : undefined;
};
