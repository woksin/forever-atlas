// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { TableCell, TableRow, Typography } from '@mui/material';
import type { Ref } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import type { RegionalReset } from '../../../Agenda/Resets/Upcoming/Upcoming';
import { formatRelative, isStale } from '../../../Design/format';
import { formatInstant } from '../../../Farming/money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { pvpText } from '../pvpText';
import type { PvpProgressRow } from './Overview';
import { distance, timestamp, weeklyWindow } from './pvpDistances';

interface RowProps {
    row: PvpProgressRow;
    regional?: RegionalReset;
    now: Date;
    rowRef?: Ref<HTMLTableRowElement>;
    link?: string;
}

export const PvpProgressTableRow = ({ row, regional, now, rowRef, link }: RowProps) => {
    const text = useTranslation(pvpText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const number = new Intl.NumberFormat(locale);
    const count = (value?: number | null) => value == null ? text.unknown : number.format(value);
    const range = (value: ReturnType<typeof distance>) => value == null ? text.unknown : fillTemplate(text.points, {
        amount: value[0] === value[1] ? count(value[0]) : `${count(value[0])}–${count(value[1])}`,
    });
    const at = timestamp(row.evidence?.observedAt);
    const future = at != null && at > now.getTime();
    const evidence = future ? undefined : row.evidence;
    const week = weeklyWindow(evidence, regional, now.getTime());
    const weeklyDistance = distance(evidence?.weeklyRankPoints, evidence?.weeklyCapMin, evidence?.weeklyCapMax);
    const weeklyCount = (amount?: number | null) => week.status === 'past' && amount != null
        ? fillTemplate(text.previousReading, { amount: count(amount) }) : count(amount);

    return <TableRow ref={rowRef} selected={!!rowRef}>
        <TableCell component='th' scope='row'>{link
            ? <Typography component={RouterLink} to={link} variant='body2'>{String(row.name)}</Typography>
            : String(row.name)}</TableCell>
        {!link && <>
            <TableCell>{count(evidence?.rank)}</TableCell>
            <TableCell>{count(evidence?.honor)}</TableCell>
            <TableCell>{count(evidence?.rankPoints)}</TableCell>
        </>}
        <TableCell>{weeklyCount(evidence?.weeklyHonor)}</TableCell>
        <TableCell>{weeklyCount(evidence?.weeklyRankPoints)}</TableCell>
        {!link && <TableCell>{range(distance(evidence?.rankPoints, evidence?.nextRankThresholdMin, evidence?.nextRankThresholdMax))}</TableCell>}
        <TableCell>
            {week.status === 'past' ? text.priorWeek : range(weeklyDistance)}
            {week.status === 'unknown' && weeklyDistance && <Typography display='block' variant='caption'>{text.captureOnly}</Typography>}
        </TableCell>
        <TableCell>{week.reset == null ? text.unknown : fillTemplate(week.client ? text.clientReset : text.agendaReset, {
            at: formatInstant(new Date(week.reset), text.unknown, locale),
        })}</TableCell>
        <TableCell>{future ? text.future : at == null ? text.noObservation : <ObservationAge at={at} now={now} />}</TableCell>
    </TableRow>;
};

const ObservationAge = ({ at, now }: { at: number; now: Date }) => {
    const text = useTranslation(pvpText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const instant = new Date(at);
    return <>
        {fillTemplate(text.observed, { age: formatRelative(instant, now, locale), at: formatInstant(instant, text.unknown, locale) })}
        {isStale(instant, now) && <Typography display='block' variant='caption' color='warning.main'>{text.stale}</Typography>}
    </>;
};
