// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Stack, Typography } from '@mui/material';
import type { WeeklyWindow } from '../../../Agenda/Week/goalSchedule';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { LevelingTargetOutlook } from './Targets';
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
    return <Stack spacing={0.25}>
        <Typography variant='subtitle2'>{fill(text.target, { level: target.target.level, date })}</Typography>
        <Typography variant='body2' color={status === 'slipping' || (!reached && pastDeadline) ? 'warning.main' : undefined}>
            {text.status[status]}{status === 'notEnoughData' && pastDeadline ? ` · ${text.status.deadlinePassed}` : ''}
        </Typography>
        <Typography variant='caption' color='text.secondary'>
            {target.character.level != null && target.character.levelObservedAt
                ? fill(text.observed, { level: target.character.level, age: formatRelative(target.character.levelObservedAt, clock.now, locale) })
                : text.observedUnknown}
        </Typography>
        {!reached && <>
            {!pastDeadline && <>
                <Typography variant='body2'>{hoursNeeded ? fill(text.needed, { fast: hours.format(hoursNeeded.fast), slow: hours.format(hoursNeeded.slow) }) : text.neededUnknown}</Typography>
                <Typography variant='body2'>{hoursAvailable != null ? fill(text.available, { hours: hours.format(hoursAvailable) })
                    : clock.windows ? text.unknownWindows : text.windowsUnavailable}</Typography>
            </>}
            <Typography variant='caption' color='text.secondary'>{fill(text.samples, { played: target.pace.played.sampleCount, calendar: target.pace.calendar.sampleCount })}</Typography>
            <Typography variant='caption' color='text.secondary'>
                {target.rested.forecast ? fill(text.rested, { low: xp.format(target.rested.forecast.low), high: xp.format(target.rested.forecast.high) }) : text.restedUnknown}
            </Typography>
        </>}
    </Stack>;
};
