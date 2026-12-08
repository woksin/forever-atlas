// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Ref } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import type { RegionalReset } from '../../../Agenda/Resets/Upcoming/Upcoming';
import { formatRelative, isStale } from '../../../Design/format';
import { formatInstant } from '../../../Farming/money';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { pvpText } from '../pvpText';
import type { PvpProgressRow } from './Overview';
import './PvpProgress.css';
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

    return <tr ref={rowRef} className={rowRef ? 'pvp-progress__row--selected' : undefined}>
        <th scope='row'>{link
            ? <RouterLink className='pvp-progress__link' to={link}>{String(row.name)}</RouterLink>
            : String(row.name)}</th>
        {!link && <>
            <td>{count(evidence?.rank)}</td>
            <td>{count(evidence?.honor)}</td>
            <td>{count(evidence?.rankPoints)}</td>
        </>}
        <td>{weeklyCount(evidence?.weeklyHonor)}</td>
        <td>{weeklyCount(evidence?.weeklyRankPoints)}</td>
        {!link && <td>{range(distance(evidence?.rankPoints, evidence?.nextRankThresholdMin, evidence?.nextRankThresholdMax))}</td>}
        <td>
            {week.status === 'past' ? text.priorWeek : range(weeklyDistance)}
            {week.status === 'unknown' && weeklyDistance && <span className='pvp-progress__caption'>{text.captureOnly}</span>}
        </td>
        <td>{week.reset == null ? text.unknown : fillTemplate(week.client ? text.clientReset : text.agendaReset, {
            at: formatInstant(new Date(week.reset), text.unknown, locale),
        })}</td>
        <td>{future ? text.future : at == null ? text.noObservation : <ObservationAge at={at} now={now} />}</td>
    </tr>;
};

const ObservationAge = ({ at, now }: { at: number; now: Date }) => {
    const text = useTranslation(pvpText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const instant = new Date(at);
    return <>
        {fillTemplate(text.observed, { age: formatRelative(instant, now, locale), at: formatInstant(instant, text.unknown, locale) })}
        {isStale(instant, now) && <span className='pvp-progress__caption pvp-progress__caption--warning'>{text.stale}</span>}
    </>;
};
