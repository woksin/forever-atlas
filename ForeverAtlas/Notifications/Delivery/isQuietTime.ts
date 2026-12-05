// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { dateInZone } from '../../Agenda/Week/weekItems';
import { DeliveryPolicy } from './Preferences/DeliveryPolicy';

/** A local wall time on a calendar date, not an offset from midnight. */
const localBoundary = (year: number, month: number, day: number, minute: number) =>
    new Date(year, month, day, Math.floor(minute / 60), minute % 60);

export const isQuietTime = (policy: DeliveryPolicy, now: Date): boolean => {
    if (!policy.quietEnabled) return false;
    const zone = Intl.DateTimeFormat().resolvedOptions().timeZone;
    const [year, month, day] = dateInZone(now, zone).split('-').map(Number);
    const overnight = policy.endMinute < policy.startMinute;
    const starts = overnight ? [day - 1, day] : [day];
    return starts.some(startDay => {
        const weekday = new Date(Date.UTC(year, month - 1, startDay)).getUTCDay();
        if (!(policy.daysMask & (1 << weekday))) return false;
        // Native local-time disambiguation uses the first occurrence on repeated hours and moves gap times forward.
        const start = localBoundary(year, month - 1, startDay, policy.startMinute);
        const end = localBoundary(year, month - 1, startDay + Number(overnight), policy.endMinute);
        return start <= now && now < end;
    });
};
