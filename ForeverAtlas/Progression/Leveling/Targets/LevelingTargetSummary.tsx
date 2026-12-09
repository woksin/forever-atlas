// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import type { PlayWindow as WeeklyWindow } from '../../../Agenda/PlayWindows/PlayWindowRules';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { LevelingTargetOutlook } from './useTargetOutlooks';
import { levelingTargetText } from './levelingTargetText';
import { targetFeasibility } from './targetFeasibility';

export interface TargetClock {
    now: Date;
    zone: string;
    windows?: readonly WeeklyWindow[];
}

export const LevelingTargetSummary = ({ target, clock }: { target: LevelingTargetOutlook; clock: TargetClock }) => {
    const text = useTranslation(levelingTargetText);
    const { fill, locale } = useMessageFormat();
    const { status, hoursNeeded, hoursAvailable, pastDeadline } = targetFeasibility(target, clock.windows ?? [], clock.now, clock.zone);
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeZone: 'UTC' }).format(new Date(`${target.target.date}T00:00:00Z`));
    const hours = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
    const xp = new Intl.NumberFormat(locale);
    const reached = status === 'observedReached';
    return <section>
        <p>{fill(text.target, { level: target.target.level, date })}</p>
        <Message severity={status === 'slipping' || (!reached && pastDeadline) ? 'warn' : 'info'} live={false}>
            {text.status[status]}{status === 'notEnoughData' && pastDeadline ? ` · ${text.status.deadlinePassed}` : ''}
        </Message>
        <p>
            {target.character.level != null && target.character.levelObservedAt
                ? fill(text.observed, { level: target.character.level, age: formatRelative(target.character.levelObservedAt, clock.now, locale) })
                : text.observedUnknown}
        </p>
        {!reached && <>
            {!pastDeadline && <>
                <p>{hoursNeeded ? fill(text.needed, { fast: hours.format(hoursNeeded.fast), slow: hours.format(hoursNeeded.slow) }) : text.neededUnknown}</p>
                <p>{hoursAvailable != null ? fill(text.available, { hours: hours.format(hoursAvailable) })
                    : clock.windows ? text.unknownWindows : text.windowsUnavailable}</p>
            </>}
            <p>{fill(text.samples, { played: target.pace.played.sampleCount, calendar: target.pace.calendar.sampleCount })}</p>
            <p>
                {target.rested.forecast ? fill(text.rested, { low: xp.format(target.rested.forecast.low), high: xp.format(target.rested.forecast.high) }) : text.restedUnknown}
            </p>
        </>}
    </section>;
};
