// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ExportedPvpProgress } from '../../../Accounts/Import/ExportedPvpProgress';
import type { RegionalReset } from '../../../Agenda/Resets/Upcoming/Upcoming';

export const distance = (points?: number | null, low?: number | null, high?: number | null): [number, number] | undefined =>
    points == null || low == null || high == null ? undefined : [Math.max(0, low - points), Math.max(0, high - points)];

export const timestamp = (value?: Date | string | null): number | undefined => {
    if (value == null) return;
    const instant = new Date(value).getTime();
    if (Number.isFinite(instant)) return instant;
};

const activeRegionalWindow = (regional: RegionalReset | undefined, now: number) => {
    const before = timestamp(regional?.previousAt);
    const after = timestamp(regional?.nextAt);
    if (before == null || after == null) return;
    if (before <= now && now < after) return { before, after };
};

export const weeklyWindow = (evidence: ExportedPvpProgress | null | undefined, regional: RegionalReset | undefined, now: number) => {
    const captured = timestamp(evidence?.observedAt);
    const clientReset = timestamp(evidence?.weeklyResetsAt);
    const agenda = activeRegionalWindow(regional, now);
    if (captured == null || captured > now) return { status: 'unknown' as const, reset: agenda?.after, client: false };

    if (clientReset != null && clientReset > captured) {
        return clientReset > now
            ? { status: 'current' as const, reset: clientReset, client: true }
            : { status: 'past' as const, reset: agenda?.after, client: false };
    }
    if (!agenda) return { status: 'unknown' as const, reset: undefined, client: false };
    return { status: captured < agenda.before ? 'past' as const : 'current' as const, reset: agenda.after, client: false };
};
