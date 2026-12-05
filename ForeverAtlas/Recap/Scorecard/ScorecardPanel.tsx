// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Alert, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { scrollTableSx } from '../../Design/responsive';
import { formatDuration, formatRate, formatSignedCopper } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import { recapText } from '../recapText';
import { AdviceWeek, LootWeek, ScorecardForWorkspace } from './Scorecard';
import { formatRange } from '../../Design/evidence';

type Format = (copper: number | undefined | null) => string;

const WeekTable = ({ label, head, children }: { label: string; head: string[]; children: ReactNode }) => (
    <TableContainer>
        <Table size='small' aria-label={label} sx={scrollTableSx}>
            <TableHead><TableRow>{head.map(title => <TableCell key={title}>{title}</TableCell>)}</TableRow></TableHead>
            <TableBody>{children}</TableBody>
        </Table>
    </TableContainer>
);

/** Estimates saved before their outcome, beside that outcome, per week. Every figure comes from the server. */
export const ScorecardPanel = ({ workspaceId, timeZone }: { workspaceId: Guid; timeZone: string }) => {
    const [scorecard] = ScorecardForWorkspace.use({ workspaceId, timeZoneId: timeZone });
    const { scorecard: text } = useTranslation(recapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const data = scorecard.data;
    const advice = data?.advice ?? [];
    const loot = data?.loot ?? [];
    const whole = new Intl.NumberFormat(locale);
    const minimum = whole.format(data?.minimumSamples ?? 0);
    const notEnough = fillTemplate(text.notEnough, { minimum });
    const copper: Format = value => value === undefined || value === null ? text.unknown : formatSignedCopper(value, false, locale);
    const rate: Format = value => formatRate(value, text.unknown, locale);
    const percent = (value: number | undefined | null) =>
        value === undefined || value === null ? text.unknown : fillTemplate(text.percent, { value: whole.format(value) });
    // An unknown upper end stays open; it is never closed with the lower end.
    const range = (low: string, high: string | undefined, same: boolean) =>
        high === undefined ? fillTemplate(text.atLeast, { low }) : same ? low : formatRange(low, high, locale);
    const known = (value: number | undefined | null) => value === undefined || value === null ? undefined : value;

    const adviceRow = (week: AdviceWeek) => {
        const high = known(week.realizedWithLootCopper);
        const highRate = known(week.realizedWithLootCopperPerHour);
        const highPercent = known(week.highPercent);
        return (
            <TableRow key={week.weekStart}>
                <TableCell>{week.weekStart}</TableCell>
                <TableCell>{whole.format(week.pairs)}</TableCell>
                <TableCell>{copper(week.estimatedCopper)} · {formatDuration(week.plannedMinutes * 60, text.unknown)}</TableCell>
                <TableCell>
                    {range(copper(week.realizedCashCopper), high === undefined ? undefined : copper(high), high === week.realizedCashCopper)}
                    {' · '}{formatDuration(week.activeSeconds, text.unknown)}
                </TableCell>
                {week.hasEnoughEvidence ? <>
                    <TableCell>{rate(week.estimatedCopperPerHour)}</TableCell>
                    <TableCell>{range(rate(week.realizedCopperPerHour), highRate === undefined ? undefined : rate(highRate), highRate === week.realizedCopperPerHour)}</TableCell>
                    <TableCell>
                        {known(week.lowPercent) === undefined
                            ? text.unknown
                            : range(percent(week.lowPercent), highPercent === undefined ? undefined : percent(highPercent), highPercent === week.lowPercent)}
                    </TableCell>
                </> : <TableCell colSpan={3}><Typography variant='body2' color='text.secondary'>{notEnough}</Typography></TableCell>}
            </TableRow>
        );
    };

    const lootRow = (week: LootWeek) => (
        <TableRow key={week.weekStart}>
            <TableCell>{week.weekStart}</TableCell>
            <TableCell>{whole.format(week.sales)}</TableCell>
            <TableCell>{copper(week.estimatedCopper)}</TableCell>
            <TableCell>{copper(week.realizedCopper)}</TableCell>
            {week.hasEnoughEvidence ? <>
                <TableCell>{percent(week.percent)}</TableCell>
                <TableCell>
                    {known(week.lowestSalePercent) === undefined || known(week.highestSalePercent) === undefined
                        ? text.unknown
                        : range(percent(week.lowestSalePercent), percent(week.highestSalePercent), week.lowestSalePercent === week.highestSalePercent)}
                </TableCell>
            </> : <TableCell colSpan={2}><Typography variant='body2' color='text.secondary'>{notEnough}</Typography></TableCell>}
        </TableRow>
    );

    return (
        <Panel title={text.title}>
            <QueryState isPerforming={scorecard.isPerforming} hasData={!!data?.timeZoneId} isAuthorized={scorecard.isAuthorized} isSuccess={scorecard.isSuccess}>
                {data?.isDemo ? <Alert severity='info'>{text.demo}</Alert> : data && <>
                    <Typography variant='body2' color='text.secondary'>
                        {fillTemplate(text.intro, { timeZone: data.timeZoneId, weeks: whole.format(data.maximumWeeks ?? 0) })}
                    </Typography>

                    <Typography variant='h3' component='h3' sx={{ fontSize: 16 }}>{text.advice.title}</Typography>
                    <Typography variant='body2' color='text.secondary'>{text.advice.source}</Typography>
                    {advice.length === 0
                        ? <Typography role='status' color='text.secondary'>{text.advice.empty}</Typography>
                        : <WeekTable label={text.advice.label} head={[text.week, text.advice.pairs, text.advice.estimate, text.advice.outcome,
                            text.advice.estimateRate, text.advice.outcomeRate, text.advice.ofEstimate]}>
                            {advice.map(adviceRow)}
                        </WeekTable>}
                    {data.excludedPairs > 0 && (
                        <Typography variant='body2' color='text.secondary'>{fillTemplate(text.advice.excluded, { count: whole.format(data.excludedPairs) })}</Typography>
                    )}

                    <Typography variant='h3' component='h3' sx={{ fontSize: 16 }}>{text.loot.title}</Typography>
                    <Typography variant='body2' color='text.secondary'>{text.loot.source}</Typography>
                    {loot.length === 0
                        ? <Typography role='status' color='text.secondary'>{text.loot.empty}</Typography>
                        : <WeekTable label={text.loot.label} head={[text.week, text.loot.sales, text.loot.estimate, text.loot.realized,
                            text.loot.ofEstimate, text.loot.spread]}>
                            {loot.map(lootRow)}
                        </WeekTable>}
                </>}
            </QueryState>
        </Panel>
    );
};
