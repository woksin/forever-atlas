// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { useId, useState, type ReactNode } from 'react';
import { PlayReceiptsInWorkspace } from '../../Agenda/PlaySessions/Listing';
import { ChartAlternative } from '../../Design/ChartAlternative';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { fillTemplate } from '../../Localization/fillTemplate';
import { aggregateRhythm, weekdayIndex } from './rhythm';
import { rhythmText } from './rhythmText';

type Rhythm = ReturnType<typeof aggregateRhythm>;

const weekdays = Array.from({ length: 7 }, (_, index) => Date.UTC(2024, 0, 1 + index)); // Monday through Sunday.
const hourAt = (hour: number) => Date.UTC(2024, 0, 1, hour);

const Plot = ({ width, height, label, children }: { width: number; height: number; label: string; children: ReactNode }) => (
    <div className='atlas-chart-alternative__scroll' tabIndex={0} role='region' aria-label={label}>
        <svg width={width} height={height} viewBox={`0 0 ${width} ${height}`} role='img' aria-label={label} fill='currentColor' fontSize={11}>
            {children}
        </svg>
    </div>
);

const HeatCell = ({ x, y, size, intensity, detail, hasRate }: {
    x: number; y: number; size: number; intensity: number; detail: string; hasRate?: boolean;
}) => (
    <g>
        <title>{detail}</title>
        <rect x={x} y={y} width={size - 2} height={size - 2} rx={2} fillOpacity={intensity ? 0.25 + 0.55 * intensity : 0.12} />
        {hasRate && <circle cx={x + (size - 2) / 2} cy={y + (size - 2) / 2} r={3} fill='none' stroke='currentColor' strokeWidth={2} />}
    </g>
);

const YearHeatmap = ({ days, locale }: { days: Rhythm['days']; locale: string }) => {
    const text = useTranslation(rhythmText);
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium' });
    const month = new Intl.DateTimeFormat(locale, { month: 'short' });
    const weekday = new Intl.DateTimeFormat(locale, { weekday: 'short', timeZone: 'UTC' });
    const minutes = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 });
    const signed = new Intl.NumberFormat(locale, { signDisplay: 'exceptZero' });
    const offset = weekdayIndex(days[0].date);
    const columns = Math.ceil((offset + days.length) / 7);
    const maxMinutes = Math.max(1, ...days.map(day => day.minutes));
    const size = 14;
    const left = 38;
    const top = 20;
    const monthLabelWidth = 30;
    const describe = (day: Rhythm['days'][number], includeDate: boolean) => [
        includeDate && date.format(day.date),
        fillTemplate(text.minutesValue, { value: minutes.format(day.minutes) }),
        day.coinCopper !== undefined && `${text.coin}: ${fillTemplate(text.copper, { value: signed.format(day.coinCopper) })}`,
        day.xpDelta !== undefined && `${text.xp}: ${signed.format(day.xpDelta)}`,
        day.deaths !== undefined && `${text.deaths}: ${day.deaths.toLocaleString(locale)}`,
    ].filter(Boolean).join(' · ');

    // One table row per week keeps the entire year available under ChartAlternative's row cap.
    const rows = Array.from({ length: columns }, (_, week) => {
        const first = week * 7 - offset;
        const firstVisible = days[Math.max(0, first)];
        return [date.format(firstVisible.date), ...weekdays.map((_, day) => {
            const entry = days[first + day];
            return entry ? describe(entry, false) : '—';
        })];
    });

    return <ChartAlternative label={text.calendar} summary={text.calendarSummary} columns={[text.weekOf, ...weekdays.map(day => weekday.format(day))]} rows={rows}>
        <Plot width={left + size * (columns - 1) + monthLabelWidth} height={top + size * 7} label={text.calendar}>
            {weekdays.map((day, index) => <text key={day} x={0} y={top + size * index + 10}>{weekday.format(day)}</text>)}
            {days.map((day, index) => {
                const x = left + size * Math.floor((index + offset) / 7);
                const y = top + size * weekdayIndex(day.date);
                return <g key={+day.date}>
                    {day.date.getDate() === 1 && <text x={x} y={12}>{month.format(day.date)}</text>}
                    <HeatCell x={x} y={y} size={size} intensity={day.minutes / maxMinutes} detail={describe(day, true)} />
                </g>;
            })}
        </Plot>
    </ChartAlternative>;
};

const WeekHeatmap = ({ hours, bestEvening, locale }: { hours: Rhythm['hours']; bestEvening: Rhythm['bestEvening']; locale: string }) => {
    const text = useTranslation(rhythmText);
    const weekday = new Intl.DateTimeFormat(locale, { weekday: 'long', timeZone: 'UTC' });
    const shortDay = new Intl.DateTimeFormat(locale, { weekday: 'short', timeZone: 'UTC' });
    const time = new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23', timeZone: 'UTC' });
    const number = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 });
    const gold = new Intl.NumberFormat(locale, { maximumFractionDigits: 4 });
    const formatRate = (value: number) => fillTemplate(text.rate, { value: gold.format(value / 10_000) });
    const maxMinutes = Math.max(1, ...hours.map(bucket => bucket.minutes));
    const size = 24;
    const left = 44;
    const top = 20;
    const rows = hours.map(({ day, hour, minutes, medianCopperPerHour }) => [
        weekday.format(weekdays[day]), time.format(hourAt(hour)), fillTemplate(text.minutesValue, { value: number.format(minutes) }),
        medianCopperPerHour === undefined ? '—' : formatRate(medianCopperPerHour),
    ]);
    const bestRate = bestEvening?.medianCopperPerHour;

    return <>
        <h3 className='recap-heading'>{text.bestEvening}</h3>
        <p className='recap-text'>{bestEvening && bestRate !== undefined ? fillTemplate(text.bestSlot, {
            day: weekday.format(weekdays[bestEvening.day]), hour: time.format(hourAt(bestEvening.hour)), rate: formatRate(bestRate),
        }) : text.noRate}</p>
        <ChartAlternative label={text.week} summary={text.weekSummary} columns={[text.weekday, text.hour, text.minutes, text.median]} rows={rows}>
            <Plot width={left + size * 24} height={top + size * 7} label={text.week}>
                {[0, 4, 8, 12, 16, 20].map(hour => <text key={hour} x={left + hour * size} y={12}>{time.format(hourAt(hour))}</text>)}
                {weekdays.map((day, index) => <text key={day} x={0} y={top + size * index + 15}>{shortDay.format(day)}</text>)}
                {hours.map((bucket, index) => <HeatCell key={index} x={left + bucket.hour * size} y={top + bucket.day * size} size={size}
                    intensity={bucket.minutes / maxMinutes} detail={rows[index].join(' · ')} hasRate={bucket.medianCopperPerHour !== undefined} />)}
            </Plot>
        </ChartAlternative>
    </>;
};

export const RhythmPanel = ({ workspaceId, now }: { workspaceId: Guid; now: Date }) => {
    const text = useTranslation(rhythmText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const id = useId();
    const [character, setCharacter] = useState('');
    const [query] = PlayReceiptsInWorkspace.use({ workspaceId });
    const characters = new Map(query.data.map(row => [row.characterId.toString(), row.name]));
    const selected = characters.has(character) ? character : '';
    const receipts = query.data.filter(row => !selected || row.characterId.toString() === selected).map(row => row.receipt);
    const rhythm = aggregateRhythm(receipts, now);
    const date = new Intl.DateTimeFormat(locale, { dateStyle: 'medium' });
    const number = new Intl.NumberFormat(locale);

    return <Panel title={text.title}>
        <p className='recap-text'>{fillTemplate(text.localTime, { zone: date.resolvedOptions().timeZone })}</p>
        <QueryState isReady={query.isReady} isPerforming={query.isPerforming} hasData={query.hasData} isAuthorized={query.isAuthorized} isSuccess={query.isSuccess}
            isEmpty={!characters.size} emptyMessage={text.empty}>
            <div className='recap-field'>
                <label htmlFor={id}>{text.character}</label>
                <select id={id} value={selected} onChange={event => setCharacter(event.target.value)}>
                    <option value=''>{text.allCharacters}</option>
                    {[...characters].sort(([, a], [, b]) => a.localeCompare(b, locale)).map(([value, name]) => <option key={value} value={value}>{name}</option>)}
                </select>
            </div>
            {rhythm.since === undefined ? <p role='status' className='recap-text recap-muted'>{text.empty}</p> : <>
                <p role='status' className='recap-text recap-muted'>{fillTemplate(text.coverage, { date: date.format(rhythm.since), count: number.format(rhythm.count) })}</p>
                <h3 className='recap-heading'>{text.calendar}</h3>
                <YearHeatmap days={rhythm.days} locale={locale} />
                <h3 className='recap-heading'>{text.week}</h3>
                <WeekHeatmap hours={rhythm.hours} bestEvening={rhythm.bestEvening} locale={locale} />
            </>}
        </QueryState>
    </Panel>;
};
