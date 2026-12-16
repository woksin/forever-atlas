// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type ReactNode } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Panel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { formatSignedCopper } from '../../Farming/money';
import { sourceLabels, sourceYieldText } from '../../Farming/Sessions/Journal/sourceYieldText';
import { CashDirection } from '../../Ledger/CashDirection';
import { useLedgerLabels } from '../../Ledger/useLedgerLabels';
import { fillTemplate } from '../../Localization/fillTemplate';
import { ChapterBetweenDates, type ChapterCash, type ChapterCoverage, type ChapterFarming, type ChapterGoal, type ChapterRecap } from './ChapterRecap';
import { chapterText } from './chapterText';

type ChapterDates = { workspaceId: Guid; timeZoneId: string; startDate: string; endDate: string };
type ChapterText = ReturnType<typeof useChapterText>;
const useChapterText = () => useTranslation(chapterText);

export const ChapterPanel = ({ workspaceId, timeZoneId, today, isDemo }: { workspaceId: Guid; timeZoneId: string; today: string; isDemo: boolean }) => {
    const text = useChapterText();
    const fieldId = useId();
    const [startDate, setStartDate] = useState('');
    const [endDate, setEndDate] = useState('');
    const valid = !!startDate && !!endDate && startDate <= endDate && endDate <= today;
    return (
        <Panel title={text.title}>
            {isDemo ? <p className='recap-text'>{text.demo}</p> : <>
                <p className='recap-text'>{text.intro}</p>
                <div className='recap-filters'>
                    <div className='recap-field'>
                        <label htmlFor={`${fieldId}-start`}>{text.start}</label>
                        <input id={`${fieldId}-start`} type='date' max={endDate || today} value={startDate} onChange={event => setStartDate(event.target.value)} />
                    </div>
                    <div className='recap-field'>
                        <label htmlFor={`${fieldId}-end`}>{text.end}</label>
                        <input id={`${fieldId}-end`} type='date' min={startDate || undefined} max={today} value={endDate} onChange={event => setEndDate(event.target.value)} />
                    </div>
                </div>
                {valid ? <ChapterResult key={`${startDate}/${endDate}/${timeZoneId}`} {...{ workspaceId, startDate, endDate, timeZoneId }} />
                    : <p className='recap-help'>{text.invalid}</p>}
            </>}
        </Panel>
    );
};

const ChapterResult = (dates: ChapterDates) => {
    const [result] = ChapterBetweenDates.use(dates);
    const text = useChapterText();
    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
            isSuccess={result.isSuccess} isEmpty={!result.data?.levelCoverage} emptyMessage={text.empty}>
            {result.data?.levelCoverage && <ChapterSections recap={result.data} timeZoneId={dates.timeZoneId} />}
        </QueryState>
    );
};

const Evidence = ({ coverage, typed, children }: { coverage: ChapterCoverage; typed?: boolean; children: ReactNode }) => {
    const text = useChapterText();
    const locale = useLocale()?.formatLocale ?? 'en';
    return <>
        <p className='recap-text recap-muted'><strong>{typed ? text.typed : text.observed}</strong>{' · '}
            {fillTemplate(typed ? text.typedCoverage : text.observedCoverage, {
                recorded: coverage.recordedDays.toLocaleString(locale), total: coverage.spanDays.toLocaleString(locale),
            })}
        </p>
        {children || <p className='recap-text recap-muted'>{text.noRecords}</p>}
    </>;
};

const Cash = ({ cash, typed }: { cash: ChapterCash; typed?: boolean }) => {
    const { categoryLabels } = useLedgerLabels();
    const locale = useLocale()?.formatLocale ?? 'en';
    return <Evidence coverage={cash.coverage} typed={typed}>
        {!!cash.kinds.length && <ul className='recap-list'>{cash.kinds.map(kind => <li key={`${kind.category}/${kind.direction}`}>
            {categoryLabels[kind.category]}: {formatSignedCopper(kind.direction === CashDirection.income ? kind.copper : -kind.copper, true, locale)}
        </li>)}</ul>}
    </Evidence>;
};

const Farming = ({ farming, typed }: { farming: ChapterFarming; typed?: boolean }) => {
    const text = useChapterText();
    const sources = sourceLabels(useTranslation(sourceYieldText));
    const locale = useLocale()?.formatLocale ?? 'en';
    return <Evidence coverage={farming.coverage} typed={typed}>
        <p className='recap-text'>{farming.activeSeconds == null ? text.noHours : fillTemplate(text.hours, {
            hours: (farming.activeSeconds / 3600).toLocaleString(locale, { maximumFractionDigits: 2 }),
        })}</p>
        {farming.hasUncountedTime && <p className='recap-help'>{text.farmTimeGap}</p>}
        {farming.bestRoutes.length ? <>
            <p className='recap-text'>{text.routes}</p>
            <ul className='recap-list'>{farming.bestRoutes.map(route => <li key={route.name}>{route.name}: {formatSignedCopper(route.netCopper, true, locale)}</li>)}</ul>
        </> : <p className='recap-text recap-muted'>{text.noRoutes}</p>}
        {!typed && (farming.bestLootSources.length ? <>
            <p className='recap-text'>{text.lootSources}</p>
            <ul className='recap-list'>{farming.bestLootSources.map(source => <li key={source.kind}>
                {sources.get(source.kind)}: {formatSignedCopper(source.lootedCopper, false, locale)}
            </li>)}</ul>
        </> : <p className='recap-text recap-muted'>{text.noLootSources}</p>)}
    </Evidence>;
};

const Goals = ({ goals, timeZoneId }: { goals: ChapterGoal[]; timeZoneId: string }) => {
    const text = useChapterText();
    const locale = useLocale()?.formatLocale ?? 'en';
    const date = new Intl.DateTimeFormat(locale, { timeZone: timeZoneId, dateStyle: 'medium' });
    return goals.length ? <ul className='recap-list'>{goals.map((goal, index) => <li key={`${goal.at}/${index}`}>
        {goal.name ?? (goal.collectibleId == null ? text.unknownGoal : fillTemplate(text.collectible, { id: goal.collectibleId }))} · {date.format(new Date(goal.at))}
    </li>)}</ul> : <p className='recap-text recap-muted'>{text.noRecords}</p>;
};

const reputationChange = (row: ChapterRecap['reputation'][number], text: ChapterText, locale: string) => {
    const points = row.points == null ? text.reputationPointsUnknown : row.points.toLocaleString(locale, { signDisplay: 'exceptZero' });
    if (row.from == null) return text.noComparison;
    return row.from === row.to ? points : `${text.standings[row.from]} → ${text.standings[row.to]} (${points})`;
};

const ChapterSections = ({ recap, timeZoneId }: { recap: ChapterRecap; timeZoneId: string }) => {
    const text = useChapterText();
    return <>
        <p className='recap-help'>{text.coverageNote}</p>
        <h3 className='recap-heading'>{text.cash}</h3>
        <Cash cash={recap.observedCash} />
        <Cash cash={recap.typedCash} typed />
        <h3 className='recap-heading'>{text.farming}</h3>
        <Farming farming={recap.observedFarming} />
        <Farming farming={recap.typedFarming} typed />
        <CharacterProgress recap={recap} />
        <h3 className='recap-heading'>{text.goalsDone}</h3>
        <Evidence coverage={recap.observedGoalsDone.coverage}>
            {!!recap.observedGoalsDone.goals.length && <>
                <p className='recap-help'>{text.observedGoalsNote}</p>
                <Goals goals={recap.observedGoalsDone.goals} timeZoneId={timeZoneId} />
            </>}
        </Evidence>
        <Evidence coverage={recap.typedGoalsDone.coverage} typed>
            <Goals goals={recap.typedGoalsDone.goals} timeZoneId={timeZoneId} />
        </Evidence>
        <h3 className='recap-heading'>{text.goalsDropped}</h3>
        <Evidence coverage={recap.typedGoalsDropped.coverage} typed>
            <Goals goals={recap.typedGoalsDropped.goals} timeZoneId={timeZoneId} />
        </Evidence>
    </>;
};

const CharacterProgress = ({ recap }: { recap: ChapterRecap }) => {
    const text = useChapterText();
    const locale = useLocale()?.formatLocale ?? 'en';
    return <>
        <h3 className='recap-heading'>{text.levels}</h3>
        <Evidence coverage={recap.levelCoverage}>
            {!!recap.levels.length && <ul className='recap-list'>{recap.levels.map(level => <li key={level.characterId.toString()}>
                {level.levelsReached.length ? fillTemplate(text.levelsReached, {
                    character: level.character, count: level.levelsReached.length.toLocaleString(locale),
                    levels: new Intl.ListFormat(locale).format(level.levelsReached.map(value => value.toLocaleString(locale))),
                }) : fillTemplate(text.noLevelGain, { character: level.character })}
            </li>)}</ul>}
        </Evidence>
        <h3 className='recap-heading'>{text.professions}</h3>
        <Evidence coverage={recap.professionCoverage}>
            {recap.professions.length ? <ul className='recap-list'>{recap.professions.map(row => <li key={`${row.characterId}/${row.profession}`}>
                {row.character} · {row.profession}: {row.skillGained == null ? text.noComparison : row.skillGained.toLocaleString(locale, { signDisplay: 'always' })}
            </li>)}</ul> : !!recap.professionCoverage.recordedDays && <p className='recap-text recap-muted'>{text.noProfessionGain}</p>}
        </Evidence>
        <h3 className='recap-heading'>{text.instances}</h3>
        <Evidence coverage={recap.instanceCoverage}>
            {!!recap.instances.length && <ul className='recap-list'>{recap.instances.map(row => <li key={`${row.name}/${row.raid}`}>
                {row.name ?? text.unknownInstance} ({row.raid == null ? text.unknownInstanceKind : row.raid ? text.raid : text.dungeon}): {row.entries.toLocaleString(locale)}
            </li>)}</ul>}
        </Evidence>
        <h3 className='recap-heading'>{text.reputation}</h3>
        <Evidence coverage={recap.reputationCoverage}>
            {recap.reputation.length ? <ul className='recap-list'>{recap.reputation.map(row => <li key={`${row.characterId}/${row.factionId}`}>
                {row.character} · {row.factionName ?? fillTemplate(text.faction, { id: row.factionId })}: {reputationChange(row, text, locale)}
            </li>)}</ul> : !!recap.reputationCoverage.recordedDays && <p className='recap-text recap-muted'>{text.noReputationMovement}</p>}
        </Evidence>
    </>;
};
