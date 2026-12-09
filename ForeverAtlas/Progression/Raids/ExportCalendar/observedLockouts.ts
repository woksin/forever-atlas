// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { WeeklyLockoutMatrix } from '../../../Agenda/Lockouts/Matrix/Matrix';
import { MatrixLockoutEvidence } from '../../../Agenda/Lockouts/Matrix/MatrixLockoutEvidence';
import { MatrixLockoutState } from '../../../Agenda/Lockouts/Matrix/MatrixLockoutState';
import { TimerKind } from '../../../Agenda/Timers/TimerKind';

/** Use the matrix's freshness decision, not the regional fixtures or undated imports. */
const observedLockouts = (matrix: WeeklyLockoutMatrix | undefined, now: number) =>
    (matrix?.instances ?? []).flatMap(instance => {
        if (instance.kind !== TimerKind.raidLockout && instance.kind !== TimerKind.dungeonLockout) return [];
        return instance.cells.flatMap(cell => {
            if (cell.evidence !== MatrixLockoutEvidence.observed ||
                (cell.state !== MatrixLockoutState.saved && cell.state !== MatrixLockoutState.resettingSoon) ||
                !cell.resetsAt || !cell.evidenceAt) return [];
            const instant = Math.floor(new Date(cell.resetsAt).getTime() / 1000) * 1000;
            return instant > now ? [{ name: instance.name, instant }] : [];
        });
    });

/** One reset per UTC second, regardless of how many characters or instances report it. */
export const upcomingLockoutResets = (matrix: WeeklyLockoutMatrix | undefined, now: Date) => {
    const byInstant = new Map<number, Set<string>>();
    for (const { name, instant } of observedLockouts(matrix, now.getTime())) {
        const names = byInstant.get(instant) ?? new Set<string>();
        names.add(name);
        byInstant.set(instant, names);
    }
    return [...byInstant].sort(([left], [right]) => left - right)
        .map(([instant, names]) => ({ at: new Date(instant), names: [...names].sort() }));
};
