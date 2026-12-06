// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box } from '@mui/material';
import { ChartAlternative } from '../../Design/ChartAlternative';
import { chartText } from '../../Design/chartText';
import { completenessLabel, formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import type { GoldBalanceHistory, GoldHistoryPoint } from './GoldHistory';
import { goldHistoryText } from './goldHistoryText';

const width = 640;
const height = 168;
const padding = 10;
const balanceBottom = 130;
const millis = (at: Date) => new Date(at).getTime();
const isValued = (point: GoldHistoryPoint): point is GoldHistoryPoint & { copper: string } => point.copper != null;

// Drawing scales copper to pixels; the displayed amounts and direction always use exact integers.
const money = (copper: bigint, locale: string) => {
    const unsigned = copper < 0n ? -copper : copper;
    const sign = copper < 0n ? '−' : '';
    return `${sign}${(unsigned / 10000n).toLocaleString(locale)}g ${unsigned % 10000n / 100n}s ${unsigned % 100n}c`;
};

const bounds = (values: bigint[]) => values.reduce<[bigint, bigint]>(([low, high], value) =>
    [value < low ? value : low, value > high ? value : high], [values[0] ?? 0n, values[0] ?? 0n]);

export const GoldHistoryChart = ({ history, label }: { history: GoldBalanceHistory; label: string }) => {
    const text = useTranslation(goldHistoryText);
    const alternative = useTranslation(chartText);
    const format = useMessageFormat();
    const exactMoney = (copper: string | bigint) => money(BigInt(copper), format.locale);
    const dateTime = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeStyle: 'short', timeZone: 'UTC' });
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' });
    const valued = history.points.filter(isValued);
    const [low, high] = bounds(valued.map(point => BigInt(point.copper)));
    const y = (copper: string) => high === low ? (balanceBottom + padding) / 2
        : balanceBottom - (Number(BigInt(copper) - low) / Number(high - low)) * (balanceBottom - padding);
    const times = [...history.points.map(point => millis(point.at)), ...history.annotations.map(note => millis(note.day))];
    const start = Math.min(...times);
    const end = Math.max(...times);
    const x = (at: Date) => end === start ? width / 2 : padding + (millis(at) - start) / (end - start) * (width - 2 * padding);
    const hasGaps = history.points.some(point => !isValued(point));

    const balanceRows = history.points.map(point => {
        const coverage = history.isAccount ? format.fill(text.coverage, { seen: point.charactersObserved, total: history.charactersInScope }) : '';
        const evidence = point.isGap ? text.gap : [isValued(point) ? completenessLabel(point.completeness, format.locale) : text.missing, coverage].filter(Boolean).join(' · ');
        return { at: millis(point.at), cells: [dateTime.format(millis(point.at)), isValued(point) ? exactMoney(point.copper) : alternative.notPublished, evidence] };
    });
    const annotationRows = history.annotations.map(note => ({ at: millis(note.day), cells: [date.format(millis(note.day)), '—', [
        note.imports ? format.fill(text.importNotes, { count: note.imports }) : '',
        note.ledgerEntries ? format.fill(text.ledgerNotes, { count: note.ledgerEntries, net: exactMoney(note.ledgerNetCopper) }) : '',
    ].filter(Boolean).join(' · ')] }));
    const rows = [...balanceRows, ...annotationRows].sort((a, b) => a.at - b.at).map(row => row.cells);

    const first = valued[0];
    const latest = valued[valued.length - 1];
    const age = latest && formatRelative(latest.at, undefined, format.locale);
    const summary = !latest ? alternative.noData : valued.length < 3
        ? format.fill(alternative.tooFew, { count: valued.length, latest: exactMoney(latest.copper), age: age ?? '' })
        : format.fill(text.summary, {
            latest: exactMoney(latest.copper), age: age ?? '', low: exactMoney(low), high: exactMoney(high),
            start: dateTime.format(millis(first.at)), end: dateTime.format(millis(latest.at)), count: valued.length,
            direction: BigInt(latest.copper) > BigInt(first.copper) ? text.up : BigInt(latest.copper) < BigInt(first.copper) ? text.down : text.equal,
        });

    return (
        <ChartAlternative label={label} summary={summary} note={hasGaps ? alternative.gapsNote : undefined}
            columns={[text.time, text.balance, text.evidence]} rows={rows}>
            {rows.length > 0 && (
                <Box>
                    <Box component='svg' viewBox={`0 0 ${width} ${height}`} role='img' aria-label={label}
                        sx={{ display: 'block', width: '100%', maxWidth: width, color: 'text.primary' }}>
                        {history.points.map((point, index) => {
                            const px = x(point.at);
                            const previous = history.points[index - 1];
                            if (!isValued(point)) return <line key={millis(point.at)} x1={px} x2={px} y1={padding} y2={balanceBottom}
                                stroke='currentColor' strokeDasharray='4 5' opacity={0.5} />;
                            const py = y(point.copper);
                            return (
                                <g key={millis(point.at)}>
                                    {previous && isValued(previous) && <line x1={x(previous.at)} y1={y(previous.copper)} x2={px} y2={py} stroke='currentColor' />}
                                    <circle cx={px} cy={py} r={4} stroke='currentColor' fill={point.completeness === SectionCompleteness.complete ? 'currentColor' : 'none'} />
                                </g>
                            );
                        })}
                        {history.annotations.map(note => {
                            const px = x(note.day);
                            return (
                                <g key={millis(note.day)} fill='currentColor'>
                                    {note.imports > 0 && <path d={`M ${px} 137 l 5 9 h -10 Z`} />}
                                    {note.ledgerEntries > 0 && <rect x={px - 4} y={151} width={8} height={8} />}
                                </g>
                            );
                        })}
                    </Box>
                    <Box component='p' sx={{ color: 'text.secondary', typography: 'caption', m: 0 }}>{text.legend}</Box>
                </Box>
            )}
        </ChartAlternative>
    );
};
