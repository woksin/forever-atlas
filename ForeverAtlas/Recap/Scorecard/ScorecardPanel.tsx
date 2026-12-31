// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { FoldedPanel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { formatDuration, formatRate, formatSignedCopper } from '../../Farming/money';
import { fillTemplate } from '../../Localization/fillTemplate';
import { recapText } from '../recapText';
import { AdviceWeek, LootWeek, ScorecardForWorkspace } from './Scorecard';
import { formatRange } from '../../Design/evidence';
import { DismissedSuggestions } from '../../Today/Actions/Listing/DismissedSuggestions';
import './ScorecardPanel.css';

type Format = (copper: number | undefined | null) => string;

const WeekTable = ({ label, head, children }: { label: string; head: string[]; children: ReactNode }) => (
    <div className='scorecard-scroll'>
        <table className='scorecard-table' aria-label={label}>
            <thead><tr>{head.map(title => <th scope='col' key={title}>{title}</th>)}</tr></thead>
            <tbody>{children}</tbody>
        </table>
    </div>
);

/** Estimates saved before their outcome, beside that outcome, per week. Every figure comes from the server. */
export const ScorecardPanel = ({ workspaceId, timeZone }: { workspaceId: Guid; timeZone: string }) => {
    const [scorecard] = ScorecardForWorkspace.use({ workspaceId, timeZoneId: timeZone });
    const { scorecard: text } = useTranslation(recapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const data = scorecard.isReady && scorecard.hasData ? scorecard.data : undefined;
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
            <tr key={week.weekStart}>
                <th scope='row'>{week.weekStart}</th>
                <td>{whole.format(week.pairs)}</td>
                <td>{copper(week.estimatedCopper)} · {formatDuration(week.plannedMinutes * 60, text.unknown)}</td>
                <td>
                    {range(copper(week.realizedCashCopper), high === undefined ? undefined : copper(high), high === week.realizedCashCopper)}
                    {' · '}{formatDuration(week.activeSeconds, text.unknown)}
                </td>
                {week.hasEnoughEvidence ? <>
                    <td>{rate(week.estimatedCopperPerHour)}</td>
                    <td>{range(rate(week.realizedCopperPerHour), highRate === undefined ? undefined : rate(highRate), highRate === week.realizedCopperPerHour)}</td>
                    <td>
                        {known(week.lowPercent) === undefined
                            ? text.unknown
                            : range(percent(week.lowPercent), highPercent === undefined ? undefined : percent(highPercent), highPercent === week.lowPercent)}
                    </td>
                </> : <td colSpan={3}><span className='scorecard-muted'>{notEnough}</span></td>}
            </tr>
        );
    };

    const lootRow = (week: LootWeek) => (
        <tr key={week.weekStart}>
            <th scope='row'>{week.weekStart}</th>
            <td>{whole.format(week.sales)}</td>
            <td>{copper(week.estimatedCopper)}</td>
            <td>{copper(week.realizedCopper)}</td>
            {week.hasEnoughEvidence ? <>
                <td>{percent(week.percent)}</td>
                <td>
                    {known(week.lowestSalePercent) === undefined || known(week.highestSalePercent) === undefined
                        ? text.unknown
                        : range(percent(week.lowestSalePercent), percent(week.highestSalePercent), week.lowestSalePercent === week.highestSalePercent)}
                </td>
            </> : <td colSpan={2}><span className='scorecard-muted'>{notEnough}</span></td>}
        </tr>
    );

    return (
        <FoldedPanel title={text.title}>
            <QueryState isReady={scorecard.isReady} isPerforming={scorecard.isPerforming} hasData={!!data?.timeZoneId} isAuthorized={scorecard.isAuthorized} isSuccess={scorecard.isSuccess}>
                {data?.isDemo ? <div role='alert'><Message severity='info' text={text.demo} live={false} /></div> : data && <>
                    <p className='scorecard-text scorecard-muted'>
                        {fillTemplate(text.intro, { timeZone: data.timeZoneId, weeks: whole.format(data.maximumWeeks ?? 0) })}
                    </p>

                    <h3 className='scorecard-heading'>{text.advice.title}</h3>
                    <p className='scorecard-text scorecard-muted'>{text.advice.source}</p>
                    {advice.length === 0
                        ? <p role='status' className='scorecard-text scorecard-muted'>{text.advice.empty}</p>
                        : <WeekTable label={text.advice.label} head={[text.week, text.advice.pairs, text.advice.estimate, text.advice.outcome,
                            text.advice.estimateRate, text.advice.outcomeRate, text.advice.ofEstimate]}>
                            {advice.map(adviceRow)}
                        </WeekTable>}
                    {data.excludedPairs > 0 && (
                        <p className='scorecard-text scorecard-muted'>{fillTemplate(text.advice.excluded, { count: whole.format(data.excludedPairs) })}</p>
                    )}

                    <h3 className='scorecard-heading'>{text.loot.title}</h3>
                    <p className='scorecard-text scorecard-muted'>{text.loot.source}</p>
                    {loot.length === 0
                        ? <p role='status' className='scorecard-text scorecard-muted'>{text.loot.empty}</p>
                        : <WeekTable label={text.loot.label} head={[text.week, text.loot.sales, text.loot.estimate, text.loot.realized,
                            text.loot.ofEstimate, text.loot.spread]}>
                            {loot.map(lootRow)}
                        </WeekTable>}
                </>}
            </QueryState>
            <DismissedSuggestions key={workspaceId.toString()} workspaceId={workspaceId} />
        </FoldedPanel>
    );
};
