// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../Exporting/ExportNotice';
import { useCallback, useId, useState } from 'react';
import { EmptyState } from '../Design/EmptyState';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { ImportHistory } from '../Accounts/Import/History/History';
import { useNow } from '../Agenda/useNow';
import { useSearchParams } from 'react-router-dom';
import { dateInZone, isValidZone } from '../Agenda/Week/weekItems';
import { DeathMapPanel } from '../Characters/Deaths/Summary/DeathMapPanel';
import { deathMapText } from '../Characters/Deaths/Summary/deathMapText';
import { CurrencyHistoryInWorkspace } from '../Characters/Roster/Currencies/History/History';
import { CharacterDirectoryEntry, CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../Design/AccessibilityContext';
import { GoldGoalsInWorkspace } from '../Goals/Gold/Progress/Progress';
import { GoalMilestonesInWorkspace } from '../Goals/Milestones/Listing/Listing';
import { GoalTreeInWorkspace } from '../Goals/Tree/Overview/Overview';
import { AuctionOutcomesInPeriod } from '../Market/Selling/Outcomes/Outcomes';
import { SessionsInWorkspace } from '../Farming/Sessions/Journal/Journal';
import { SentMailInWorkspace } from '../Inventory/OutgoingMail/Sent/Sent';
import { MailInTransitForWorkspace } from '../Inventory/OutgoingMail/Transit/Transit';
import { RealizedLedgerReview } from '../Ledger/Statement/Review/Review';
import { AlertsInWorkspace } from '../Notifications/AlertHistory/Listing/Listing';
import { ProfessionRecordsInWorkspace } from '../Professions/Matrix/Records/Records';
import { PlayedTimeInWorkspace } from '../Progression/Leveling/PlayedTime/PlayedTime';
import { PinnedJournalNote } from '../Characters/Journal/Listing/PinnedJournalNote';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { fillTemplate } from '../Localization/fillTemplate';
import { PersonalBestsPanel } from './Bests/PersonalBestsPanel';
import { usePreviousRecapVisit } from './Bests/usePreviousRecapVisit';
import { JourneyRead, JourneyReadResult } from './JourneyRead';
import { alertsBlock, auctionOutcomesBlock, cooldownBlock, currencyBlock, farmBlock, goalsBlock, goldBlock, importsBlock, journeyBlocks, ledgerBlock, mailInTransitBlock, playedTimeBlock, readStatus, sentMailBlock, withGdkpGoldContext, RecapBlock, RecapContext } from './recapBlocks';
import { recapHighlights } from './recapHighlights';
import { recapMarkdown } from './recapMarkdown';
import { containsInstant, formatInZone, recapPeriod, recapPreviousRange, RecapPeriod } from './recapPeriod';
import { useLedgerLabels } from '../Ledger/useLedgerLabels';
import { notificationsText } from '../Notifications/notificationsText';
import { recapText } from './recapText';
import { ChapterPanel } from './Chapter/ChapterPanel';
import { SagaPage } from './Saga/SagaPage';
import { sagaTemplates } from './Saga/sagaTemplates';
import { FeatsPanel } from './Feats/FeatsPanel';
import { featsText } from './Feats/featsText';
import { GainsPanel } from './Gains/GainsPanel';
import { RhythmPanel } from './Rhythm/RhythmPanel';
import { rhythmText } from './Rhythm/rhythmText';
import { ScorecardPanel } from './Scorecard/ScorecardPanel';
import { ScreenshotIndexPanel } from './Screenshots/ScreenshotIndexPanel';
import { formatRange } from '../Design/evidence';
import { TimeCapsulesPanel } from './TimeCapsules/TimeCapsulesPanel';
import { WeeklyReviewPanel } from './WeeklyReview/WeeklyReviewPanel';
import { weeklyReviewText } from './WeeklyReview/weeklyReviewText';
import './RecapPage.css';

type ReadStatus = RecapBlock['status'];

const isQuiet = (block: RecapBlock) => !block.status && !!block.empty && !block.summary && !block.rows?.length;

const combinedStatus = (...reads: Parameters<typeof readStatus>[0][]): ReadStatus =>
    reads.some(read => readStatus(read) === 'unavailable') ? 'unavailable' : reads.some(read => readStatus(read) === 'loading') ? 'loading' : undefined;

const RecapSection = ({ block }: { block: RecapBlock }) => {
    const heading = useId();
    const { section } = useTranslation(recapText);
    return (
        <Surface as='section' className='recap-section' aria-labelledby={heading}>
            <h2 id={heading} className='recap-heading'>{block.title}</h2>
            <p className='recap-text recap-muted'>{fillTemplate(section.source, { source: block.source })}</p>
            {block.status === 'loading' && <p role='status' className='recap-text recap-muted'>{section.loading}</p>}
            {block.status === 'unavailable' && <p className='recap-text recap-error'>{section.unavailable}</p>}
            {!block.status && <>
                {block.empty && <p className='recap-text recap-muted'>{section.noData}</p>}
                {block.summary && <p className='recap-text'>{block.summary}</p>}
                {!!block.rows?.length && (
                    <ul className='recap-rows'>
                        {block.rows.map((row, index) => <li key={index}>{row}</li>)}
                    </ul>
                )}
            </>}
            {block.note && <p className='recap-text recap-muted'>{block.note}</p>}
        </Surface>
    );
};

/** A section with entries starts closed, with its title and total showing; opening it shows the entries, the source and the note. */
const FoldedRecapSection = ({ block }: { block: RecapBlock }) => {
    const { section } = useTranslation(recapText);
    return (
        <details className='atlas-panel atlas-panel--folded'>
            <summary className='atlas-panel__summary'>
                <h2 className='atlas-panel__title'>{block.title}</h2>
                <span className='recap-total'>{block.summary ?? fillTemplate(section.rows, { count: block.rows?.length ?? 0 })}</span>
            </summary>
            <div className='atlas-panel__body'>
                <ul className='recap-rows'>
                    {block.rows?.map((row, index) => <li key={index}>{row}</li>)}
                </ul>
                <p className='recap-text recap-muted'>{fillTemplate(section.source, { source: block.source })}</p>
                {block.note && <p className='recap-text recap-muted'>{block.note}</p>}
            </div>
        </details>
    );
};

/** Sections without data share one line; opening it shows each with its source and what the source does not cover. */
const QuietSections = ({ blocks }: { blocks: RecapBlock[] }) => {
    const { section } = useTranslation(recapText);
    if (blocks.length === 0) return null;
    return (
        <details>
            <summary className='recap-text recap-muted'>{fillTemplate(section.quiet, { sections: blocks.map(block => block.title).join(', ') })}</summary>
            <div className='recap-quiet'>{blocks.map(block => <RecapSection key={block.title} block={block} />)}</div>
        </details>
    );
};

const CopyRecap = ({ period, isDemo, blocks }: { period: RecapPeriod; isDemo: boolean; blocks: RecapBlock[] }) => {
    const [message, setMessage] = useState('');
    const [isCopying, setIsCopying] = useState(false);
    const text = useTranslation(recapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const copy = async () => {
        setIsCopying(true);
        setMessage('');
        try {
            await navigator.clipboard.writeText(recapMarkdown(text, period, isDemo, blocks, locale));
            setMessage(text.copy.copied);
        } catch {
            setMessage(text.copy.failed);
        } finally {
            setIsCopying(false);
        }
    };
    return (
        <div className='recap-copy'>
            <ExportNotice audience={ExportAudience.Private} />
            <Button variant='outline' disabled={isCopying || blocks.some(block => block.status === 'loading')} onClick={copy}>{text.copy.button}</Button>
            <p role='status' className='recap-text'>{message}</p>
        </div>
    );
};

const useTimelines = (characters: CharacterDirectoryEntry[]) => {
    const [timelines, setTimelines] = useState<Record<string, JourneyReadResult>>({});
    const report = useCallback((key: string, result: JourneyReadResult) => {
        setTimelines(previous => ({ ...previous, [key]: result }));
    }, []);
    const results = characters.map(character => ({ character, result: timelines[character.id.toString()] }));
    let status: ReadStatus;
    if (results.some(({ result }) => !result || result.status === 'loading')) status = 'loading';
    else if (results.some(({ result }) => result.status === 'unavailable')) status = 'unavailable';
    const moments = results.flatMap(({ character, result }) => result?.status === 'ready'
        ? result.moments.map(moment => ({ name: character.name, characterId: character.id.toString(), isDemo: character.isDemo, moment })) : []);
    return { report, status, moments };
};

type ContentProps = { workspaceId: Guid; period: RecapPeriod; now: Date; isDemo: boolean; copyOnly: boolean; previousVisit?: Date };

const RecapContent = ({ workspaceId, period, now, isDemo, copyOnly, previousVisit }: ContentProps) => {
    const [ledger] = RealizedLedgerReview.use({ workspaceId, startDate: period.start, endDate: period.end, timeZoneId: period.timeZone });
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const [cooldowns] = ProfessionRecordsInWorkspace.use({ workspaceId });
    const [imports] = ImportHistory.use({ workspaceId });
    const [alerts] = AlertsInWorkspace.use({ workspaceId });
    const [played] = PlayedTimeInWorkspace.use({ workspaceId });
    const [currencies] = CurrencyHistoryInWorkspace.use({ workspaceId });
    const [sentMail] = SentMailInWorkspace.use({ workspaceId });
    const [inTransit] = MailInTransitForWorkspace.use({ workspaceId });
    const [milestones] = GoalMilestonesInWorkspace.use({ workspaceId });
    const [treeGoals] = GoalTreeInWorkspace.use({ workspaceId });
    const [goldGoals] = GoldGoalsInWorkspace.use({ workspaceId });
    const [auctions] = AuctionOutcomesInPeriod.use({ workspaceId, startDate: period.start, endDate: period.end, timeZoneId: period.timeZone });
    const { preferences } = useAccessibility();
    const text = useTranslation(recapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { categoryLabels: ledgerCategories } = useLedgerLabels();
    const { categories: notificationCategories } = useTranslation(notificationsText);
    const context: RecapContext = { text, locale, ledgerCategories, notificationCategories };
    const directoryStatus = readStatus(directory);
    const characters = directoryStatus ? [] : directory.data;
    const timelines = useTimelines(characters);
    const names = new Map(characters.map(character => [character.id.toString(), character.name]));
    const nameOf = (id: Guid | null | undefined) => id ? names.get(id.toString()) ?? text.common.unknownCharacter : text.common.account;
    const inPeriod = containsInstant(period, now);
    const formatAt = formatInZone(locale, period.timeZone, preferences.timeFormat);
    const journeyStatus = directoryStatus ?? timelines.status;
    const journey = journeyBlocks(context, timelines.moments.filter(({ moment }) => inPeriod(moment.occurredAt)), formatAt)
        .map(block => ({ ...block, status: journeyStatus }));
    const playedCharacters = played.data?.characters ?? [];

    const highlights = recapHighlights(context, period, now, isDemo, {
        ledger: { data: ledger.data, status: readStatus(ledger) },
        sessions: { data: sessions.data, status: readStatus(sessions) },
        played: { data: playedCharacters, status: readStatus(played) },
        journey: { data: timelines.moments, status: journeyStatus },
    });
    const blocks: RecapBlock[] = [
        ...highlights,
        { ...ledgerBlock(context, ledger.data?.current), status: readStatus(ledger) },
        { ...farmBlock(context, sessions.data, inPeriod, formatAt, nameOf), status: readStatus(sessions) },
        ...journey,
        { ...withGdkpGoldContext(context, goldBlock(context, characters, period, inPeriod, formatAt), ledger.data?.current), status: directoryStatus },
        { ...playedTimeBlock(context, playedCharacters, period, inPeriod, formatAt), status: readStatus(played) },
        { ...currencyBlock(context, currencies.data, period, inPeriod, formatAt, nameOf), status: readStatus(currencies) },
        { ...sentMailBlock(context, sentMail.data, period, inPeriod, formatAt), status: readStatus(sentMail) },
        { ...mailInTransitBlock(context, inTransit.data, inPeriod, formatAt), status: readStatus(inTransit) },
        { ...goalsBlock(context, milestones.data, treeGoals.data[0]?.goals ?? [], goldGoals.data[0]?.goals ?? [], inPeriod, formatAt), status: combinedStatus(milestones, treeGoals, goldGoals) },
        { ...auctionOutcomesBlock(context, auctions.data), status: readStatus(auctions) },
        { ...alertsBlock(context, alerts.data ?? [], inPeriod, formatAt), status: readStatus(alerts) },
        { ...cooldownBlock(context, cooldowns.data, inPeriod, formatAt, nameOf), status: readStatus(cooldowns) },
        { ...importsBlock(context, imports.data, inPeriod, formatAt), status: readStatus(imports) },
    ];
    return (
        <>
            {characters.map(character => <JourneyRead key={character.id.toString()} id={character.id} report={timelines.report} />)}
            <CopyRecap key={`${period.start}/${period.end}/${period.timeZone}`} period={period} isDemo={isDemo} blocks={blocks} />
            {copyOnly
                ? blocks.some(block => block.status === 'loading') && <p role='status' className='recap-text recap-muted'>{text.section.loading}</p>
                : <>
                    {blocks.filter(block => !isQuiet(block)).map(block => !block.status && block.rows?.length && !highlights.includes(block)
                        ? <FoldedRecapSection key={block.title} block={block} /> : <RecapSection key={block.title} block={block} />)}
                    <QuietSections blocks={blocks.filter(isQuiet)} />
                </>}
            {!copyOnly && <>
                <PersonalBestsPanel workspaceId={workspaceId} timeZoneId={period.timeZone} previousVisit={previousVisit}
                    now={now} names={names} roster={characters} />
                <PinnedJournalNote workspaceId={workspaceId} characterName={id => names.get(id)} recap />
                <ScorecardPanel workspaceId={workspaceId} timeZone={period.timeZone} />
                <GainsPanel workspaceId={workspaceId} timeZone={period.timeZone} now={now} />
                <ChapterPanel workspaceId={workspaceId} timeZoneId={period.timeZone} today={dateInZone(now, period.timeZone)} isDemo={isDemo} />
                <ScreenshotIndexPanel workspaceId={workspaceId} timeZone={period.timeZone} isDemo={isDemo} />
            </>}
        </>
    );
};

const browserZone = () => Intl.DateTimeFormat().resolvedOptions().timeZone;

enum RecapMode {
    Recap,
    Weekly,
    Feats,
    Rhythm,
    Deaths,
    Saga,
}

export const RecapFilters = ({ workspaceId, isDemo, copyOnly = false, reviewWeek = '', initialZone = browserZone, previousVisit }: {
    workspaceId: Guid; isDemo: boolean; copyOnly?: boolean; reviewWeek?: string; initialZone?: () => string; previousVisit?: Date;
}) => {
    const now = useNow();
    const { page, period: periodText } = useTranslation(recapText);
    const reviewText = useTranslation(weeklyReviewText);
    const featText = useTranslation(featsText);
    const rhythm = useTranslation(rhythmText);
    const deaths = useTranslation(deathMapText);
    const saga = useTranslation(sagaTemplates);
    const locale = useLocale()?.formatLocale ?? 'en';
    const fieldId = useId();
    const [mode, setMode] = useState(reviewWeek ? RecapMode.Weekly : RecapMode.Recap);
    const weekly = mode === RecapMode.Weekly;
    const feats = mode === RecapMode.Feats;
    const showRhythm = mode === RecapMode.Rhythm;
    const showDeaths = mode === RecapMode.Deaths;
    const usesDateFilters = !showRhythm && !showDeaths;
    const [picked, setPicked] = useState(reviewWeek);
    const [timeZone, setTimeZone] = useState(initialZone);
    const zoneOk = isValidZone(timeZone);
    const today = zoneOk ? dateInZone(now, timeZone) : '';
    const period = zoneOk ? recapPeriod(periodText, picked || (weekly ? today : ''), today, timeZone) : undefined;
    const invalidDate = zoneOk && !period;
    const currentWeek = weekly && zoneOk ? recapPeriod(periodText, today, today, timeZone) : undefined;
    const previousWeek = currentWeek && recapPreviousRange(currentWeek);
    const modes = [
        { value: RecapMode.Recap, label: reviewText.recap },
        { value: RecapMode.Weekly, label: reviewText.review },
        { value: RecapMode.Feats, label: featText.title },
        { value: RecapMode.Rhythm, label: rhythm.title },
        { value: RecapMode.Deaths, label: deaths.title },
        { value: RecapMode.Saga, label: saga.title },
    ];
    const modePicker = !copyOnly && <div className='recap-mode'>
        {modes.map(({ value, label }) => <Button key={value} aria-pressed={mode === value} variant={mode === value ? 'solid' : 'outline'}
            onClick={() => setMode(value)}>{label}</Button>)}
    </div>;
    const zoneField = <div className='recap-field'>
        <label htmlFor={`${fieldId}-zone`}>{page.timeZoneLabel}</label>
        <TextInput id={`${fieldId}-zone`} value={timeZone} onChange={value => setTimeZone(value.trim())} invalid={!zoneOk}
            aria-describedby={`${fieldId}-zone-help`} />
        <p id={`${fieldId}-zone-help`} className={zoneOk ? 'recap-help' : 'recap-help recap-error'}>{zoneOk ? page.timeZoneHint : page.timeZoneInvalid}</p>
    </div>;
    if (mode === RecapMode.Saga) return <>
        {modePicker}
        {!isDemo && <div className='recap-filters'>{zoneField}</div>}
        {(zoneOk || isDemo) && <SagaPage workspaceId={workspaceId} timeZoneId={timeZone} today={today} isDemo={isDemo} />}
    </>;
    return (
        <>
            {isDemo && !feats && !showDeaths && <div role='alert'><Message severity='info' text={page.demo} live={false} /></div>}
            {modePicker}
            {weekly && <p className='recap-text'>{reviewText.intro}</p>}
            {usesDateFilters && <div className='recap-filters'>
                {!feats && <div className='recap-field'>
                    <label htmlFor={`${fieldId}-date`}>{weekly ? reviewText.date : page.dateLabel}</label>
                    <input id={`${fieldId}-date`} autoFocus={copyOnly} type='date' max={today} value={picked || (weekly ? today : '')} onChange={event => setPicked(event.target.value)}
                        aria-invalid={invalidDate || undefined} aria-describedby={invalidDate || !weekly ? `${fieldId}-date-help` : undefined} />
                    {(invalidDate || !weekly) && <p id={`${fieldId}-date-help`} className={invalidDate ? 'recap-help recap-error' : 'recap-help'}>{invalidDate ? page.dateInvalid : page.dateHint}</p>}
                </div>}
                {zoneField}
                {weekly && previousWeek && <>
                    <Button variant='ghost' className='recap-filter-button' onClick={() => setPicked(today)}>{reviewText.currentWeek}</Button>
                    <Button variant='ghost' className='recap-filter-button' onClick={() => setPicked(previousWeek.start)}>{reviewText.lastWeek}</Button>
                </>}
                {mode === RecapMode.Recap && picked && <Button variant='ghost' className='recap-filter-button' onClick={() => setPicked('')}>{page.useLast7Days}</Button>}
            </div>}
            {feats && zoneOk && <FeatsPanel workspaceId={workspaceId} timeZoneId={timeZone} now={now} previousVisit={previousVisit} />}
            {showRhythm && <RhythmPanel workspaceId={workspaceId} now={now} />}
            {showDeaths && <DeathMapPanel key={workspaceId.toString()} workspaceId={workspaceId} />}
            {!feats && usesDateFilters && period && <>
                <p role='status' className='recap-text'>{fillTemplate(page.range, { label: period.label, range: formatRange(period.start, period.end, locale), timeZone: period.timeZone })}</p>
                {weekly ? <WeeklyReviewPanel key={`${period.start}/${period.timeZone}`} workspaceId={workspaceId} period={period} isDemo={isDemo}
                    canCarry={period.start === previousWeek?.start} />
                    : <RecapContent workspaceId={workspaceId} period={period} now={now} isDemo={isDemo} copyOnly={copyOnly} previousVisit={previousVisit} />}
            </>}
        </>
    );
};

const RecapWorkspace = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const previousVisit = usePreviousRecapVisit(workspaceId.toString());
    const [params] = useSearchParams();
    const reviewWeek = params.get('reviewWeek') ?? '';
    const reviewZone = reviewWeek ? params.get('reviewZone') ?? '' : '';
    const initialZone = () => isValidZone(reviewZone) ? reviewZone : browserZone();
    return <RecapFilters key={`${reviewWeek}/${reviewZone}`} workspaceId={workspaceId} isDemo={isDemo}
        reviewWeek={reviewWeek} initialZone={initialZone} previousVisit={previousVisit} />;
};

export const RecapPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { page } = useTranslation(recapText);
    return (
        <section className='recap-page'>
            <h1 className='recap-title'>{page.title}</h1>
            {selected ? (
                <>
                    <p className='recap-text'>{page.intro}</p>
                    <RecapWorkspace key={selected.id.toString()} workspaceId={selected.id} isDemo={selected.isDemo} />
                    {!selected.isDemo && <TimeCapsulesPanel key={`capsules:${selected.id}`} workspaceId={selected.id} />}
                </>
            ) : (
                isLoading || isFailed ? <p className='recap-text recap-muted'>{isLoading ? page.loadingWorkspaces : page.workspacesFailed}</p> : <EmptyState reason='noImport' section='recap' message={page.noWorkspace} />
            )}
        </section>
    );
};
