// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { AgendaMailExpiry } from '../../Agenda/Mailbox/Expiring/Expiring';
import type { AgendaTimer } from '../../Agenda/Timers/Listing/Listing';
import { TimerKind } from '../../Agenda/Timers/TimerKind';
import { TimerStatus } from '../../Agenda/Timers/TimerStatus';
import { fillTemplate } from '../../Localization/fillTemplate';
import { containsVisitInstant } from '../../Recap/recapPeriod';
import type { DigestText } from './digestText';
import type { VisitWindow } from './visitContext';

interface AgendaDigestContext {
    text: DigestText;
    visit: VisitWindow;
    formatAt: (value: Date) => string;
    nameOf: (id: { toString(): string }) => string;
}

const timerState = (timer: AgendaTimer, text: DigestText) => {
    if (timer.kind === TimerKind.raidLockout || timer.kind === TimerKind.dungeonLockout) return text.expiryPassed;
    return timer.status === TimerStatus.ready ? text.ready : text.readyTimePassed;
};

const governsReadiness = (timer: AgendaTimer) =>
    timer.status !== TimerStatus.unknown && !timer.supersededByObserved && !timer.heldBySharedGroup;

export const timerChanges = (timers: AgendaTimer[], { text, visit, formatAt, nameOf }: AgendaDigestContext): string[] => {
    const inVisit = containsVisitInstant(visit.previous, visit.current);
    return timers.filter(governsReadiness).flatMap(timer => {
        const at = timer.effectiveReadyAt;
        if (+new Date(timer.recordedAt) <= +visit.current && at && inVisit(at)) {
            return [fillTemplate(text.timerRow, { at: formatAt(at), character: nameOf(timer.characterId), label: timer.label, state: timerState(timer, text) })];
        }
        return [];
    });
};

const mailWarningMs = 24 * 60 * 60 * 1000;

const newlyApproaching = (row: AgendaMailExpiry, visit: VisitWindow) => {
    if (row.isStale) return false;
    const expiry = +new Date(row.earliestExpiresAt);
    const knownWarningAt = Math.max(expiry - mailWarningMs, +new Date(row.observedAt));
    return expiry > +visit.current && knownWarningAt <= +visit.current && knownWarningAt > +visit.previous;
};

export const mailChanges = (mail: AgendaMailExpiry[], { text, visit, formatAt, nameOf }: AgendaDigestContext): string[] => {
    const inVisit = containsVisitInstant(visit.previous, visit.current);
    return mail.filter(row => +new Date(row.observedAt) <= +visit.current).flatMap(row => {
        const template = inVisit(row.earliestExpiresAt) ? text.mailPassed : newlyApproaching(row, visit) ? text.mailSoon : undefined;
        if (!template) return [];
        return [fillTemplate(template, {
            character: nameOf(row.characterId), at: formatAt(row.earliestExpiresAt), observedAt: formatAt(row.observedAt),
        })];
    });
};
