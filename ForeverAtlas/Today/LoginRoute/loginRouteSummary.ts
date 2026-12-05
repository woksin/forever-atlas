// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { formatRange } from '../../Design/evidence';
import { formatRelative } from '../../Design/format';
import type { LoginReason } from './LoginReason';
import type { useLoginRoute } from './useLoginRoute';

type Route = ReturnType<typeof useLoginRoute>;
type Stop = Route['stops'][number];

export const reasonAge = (reason: LoginReason, { now, checklistText, format }: Route): string => {
    const ageLabel = reason.oldestEvidence ? checklistText.oldestEvidenceAge : checklistText.evidenceAge;
    return reason.evidenceAt ? format.fill(ageLabel, { age: formatRelative(reason.evidenceAt, now, format.locale) }) : checklistText.unknownAge;
};

export const reasonWarning = (reason: LoginReason, { text }: Route): string | undefined =>
    reason.stale ? text.stale : reason.verify ? text.verify : undefined;

export const stopState = ({ stale, verifyOnly, fits }: Stop, { text }: Route): string | undefined =>
    stale ? text.stale : verifyOnly ? text.verify : fits === true ? text.inSession : fits === false ? text.later : undefined;

const reasonLine = (reason: LoginReason, route: Route): string =>
    [reason.label, reason.instanceCap ? route.capText.range(reason.instanceCap) : undefined, reasonAge(reason, route), reason.someUndated ? route.checklistText.undatedEvidence : undefined,
        reasonWarning(reason, route), reason.usesFixture ? route.checklistText.fixture : undefined].filter(Boolean).join(' · ');

/** The route as plain text: one numbered stop per character, every reason with its evidence age and warning. */
export const loginRouteSummary = (route: Route): string => {
    const { text, stops, availableMinutes, format } = route;
    if (stops.length === 0) return '';
    const budget = availableMinutes === undefined ? text.noBudget : format.fill(text.budget, { minutes: availableMinutes });
    return [
        text.title,
        `${budget} · ${text.estimateNote}`,
        ...stops.flatMap((stop, index) => [
            [`${index + 1}. ${stop.character.name.toString()}`, stopState(stop, route), format.fill(text.range, { range: formatRange(String(stop.low), String(stop.high), format.locale) })].filter(Boolean).join(' · '),
            ...(stop.hearth ? [`   ${stop.hearth}`] : []),
            ...stop.rows.map(row => `   - ${reasonLine(row, route)}`),
        ]),
    ].join('\n');
};
