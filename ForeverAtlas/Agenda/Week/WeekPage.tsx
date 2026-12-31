// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../Exporting/ExportNotice';
import { useId, useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { useLocation } from 'react-router-dom';
import { Button, Surface } from '@cratis/components/Common';
import { Message, Tag, type TagSeverity } from '@cratis/components/Display';
import { AboutNumbers } from '../../Design/AboutNumbers';
import { followAnchor } from '../../Design/followAnchor';
import { useScrollToAnchor } from '../../Design/useScrollToAnchor';
import '../../Design/LabeledField.css';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import '../agenda.css';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { RaidPlansInWorkspace } from '../../Progression/Raids/Plans/Plans';
import { useLinkedRaidPrep } from '../../Progression/RaidPrep/Summary/useLinkedRaidPrep';
import { forActiveGoalOwners, goldGoalProgress, treeGoalProgress, workspaceGoalOverview } from '../../Goals/goalProgress';
import { GoalTreeInWorkspace } from '../../Goals/Tree/Overview/Overview';
import { goalTreeText } from '../../Goals/Tree/goalTreeText';
import { UpcomingResets } from '../Resets/Upcoming/Upcoming';
import { useAgendaItems } from '../useAgendaItems';
import { useNow } from '../useNow';
import { usePrepWindows } from '../EventPrep/Listing/usePrepWindows';
import { AgendaCalendarExport } from '../Export/Calendar/AgendaCalendarExport';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { useCharacterFilter } from '../../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../../Characters/Filter/CharacterFilterSelect';
import { QueryState } from '../../Design/QueryState';
import { buildWeek, dateInZone, isValidZone, weekDates, WeekItem } from './weekItems';
import { goalWeekItems } from './goalWeekItems';
import { downloadWeekCalendar } from './downloadWeekCalendar';
import { WeekBlocksInWorkspace } from '../WeekPlan/Listing/Listing';
import { NotificationDeliveryForWorkspace } from '../../Notifications/Delivery/Preferences/Preferences';
import { PrintActions } from '../../Design/PrintActions';
import { plannedBlockLine, PlannedBlockRow, weekPlanAnchor, WeekPlanner, type WeekBlockDraft } from './WeekPlanner';
import { useSavedCandidates } from './useSavedCandidates';
import { GoalSchedulePanel } from './GoalSchedulePanel';
import { WeekLevelingTargets } from './WeekLevelingTargets';
import { WeekSection } from './WeekSection';
import type { PlannedBlock } from './weekPlan';
import { agendaText } from '../agendaText';
import { AgendaSectionNav } from '../Navigation/AgendaSectionNav';
import { fillTemplate } from '../../Localization/fillTemplate';
import { PlayReceiptsPanel } from '../PlaySessions/Listing/PlayReceiptsPanel';
import { dungeonPartyWeekDraft } from '../DungeonParty/Planning/dungeonPartyWeekDraft';

// Stable empty lists, so the schedule proposal is not recomputed while the goals are still loading.
const noGoals: never[] = [];
const noGoldGoals: never[] = [];

const browserZone = (): string => Intl.DateTimeFormat().resolvedOptions().timeZone;
const today = (): string => new Date().toLocaleDateString('en-CA');

const timeIn = (at: Date, timeZone: string, locale: string, showDate?: boolean): string => {
    // Intl does not allow timeZoneName together with timeStyle or dateStyle.
    const date: Intl.DateTimeFormatOptions = showDate ? { year: 'numeric', month: 'short', day: 'numeric' } : {};
    return new Intl.DateTimeFormat(locale, { ...date, hour: 'numeric', minute: '2-digit', timeZoneName: 'short', timeZone }).format(at);
};
const dayTitle = (date: string, locale: string): string =>
    new Intl.DateTimeFormat(locale, { dateStyle: 'full', timeZone: 'UTC' }).format(new Date(`${date}T00:00:00Z`));

const itemLine = (item: WeekItem, timeZone: string, locale: string, text: ReturnType<typeof agendaText.forLocale>, prep?: string, showDate?: boolean): string =>
    [item.statusLabel, item.title, item.sourceLabel, timeIn(item.at, timeZone, locale, showDate)].join(' · ') +
    (item.unverified ? text.week.verifyPlaceholder : '') + (!item.cancelled && prep ? fillTemplate(text.week.prep, { prep }) : '');

const tagSeverity: Record<WeekItem['statusTone'], TagSeverity> = { success: 'success', info: 'info', default: 'secondary', warning: 'warn', error: 'danger' };

const WeekRow = ({ item, timeZone, showDate, prep }: { item: WeekItem; timeZone: string; showDate?: boolean; prep?: string }) => {
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    return (
    <div className='agenda-inline agenda-block-row'>
        <Tag severity={tagSeverity[item.statusTone]} value={item.statusLabel} />
        <div className='agenda-row-body'>
            <p className={item.cancelled ? 'agenda-text agenda-struck' : 'agenda-text'}>{item.title}</p>
            <div className='agenda-caption agenda-secondary'>
                {item.sourceLabel} · {timeIn(item.at, timeZone, locale, showDate)}
                {item.unverified && text.week.verifyPlaceholder}
                {!item.cancelled && prep && fillTemplate(text.week.prep, { prep })}
            </div>
        </div>
    </div>
    );
};

const Week = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const text = useTranslation(agendaText);
    const startDateId = useId();
    const locale = useLocale()?.formatLocale ?? 'en';
    const args = { workspaceId };
    const now = useNow();
    const { items: agendaItems, timers, reminders, mail, goldGoals, equipment } = useAgendaItems(workspaceId, now);
    const [editing, setEditing] = useState<{ revision: number; draft: WeekBlockDraft }>();
    const editProposal = (draft: WeekBlockDraft) => {
        setEditing(previous => ({ revision: (previous?.revision ?? 0) + 1, draft }));
        // The new draft remounts the planner, so its section is opened after that.
        requestAnimationFrame(() => followAnchor(weekPlanAnchor));
    };
    const saved = useSavedCandidates(workspaceId, now);
    const [trees] = GoalTreeInWorkspace.use(args);
    const { state: goalStates } = useTranslation(goalTreeText);
    const tree = workspaceGoalOverview(trees, workspaceId);
    const gold = workspaceGoalOverview(goldGoals, workspaceId);
    const [raids] = RaidPlansInWorkspace.use(args);
    const prep = useLinkedRaidPrep(workspaceId);
    const prepByPlan = new Map(prep.map(summary => [summary.raidPlanId.toString(), `${summary.readyCount}/${summary.totalCount}`]));
    const [resets] = UpcomingResets.use();
    const [directory] = CharactersInWorkspace.use(args);
    const characters = useCharacterNames(workspaceId.toString());
    const filter = useCharacterFilter(characters);
    const [startDate, setStartDate] = useState(today);
    const [timeZone, setTimeZone] = useState(browserZone);
    const location = useLocation();
    const partyDraft = dungeonPartyWeekDraft(location.state, workspaceId.toString(), startDate);
    const partyDraftKey = partyDraft ? location.key : undefined;
    useScrollToAnchor(weekPlanAnchor);
    const [exportFailed, setExportFailed] = useState(false);
    const [blockQuery] = WeekBlocksInWorkspace.use(args);
    const prepWindows = usePrepWindows(workspaceId);
    const [delivery] = NotificationDeliveryForWorkspace.use(args);
    const quiet = delivery.data.find(row => row.id.toString() === workspaceId.toString());
    // Planned blocks are the player's own local day and clock time (ADR 0158); they are not instants and stay put when the zone changes.
    const allBlocks = useMemo((): PlannedBlock[] => blockQuery.data.map(block => ({
        id: block.id.toString(),
        characterId: block.characterId ? block.characterId.toString() : undefined,
        kind: block.kind,
        title: block.title,
        day: block.day,
        startMinute: block.startMinute,
        minutes: block.minutes,
        source: block.source,
        sourceId: block.sourceId ? block.sourceId.toString() : undefined,
    })).sort((left, right) => left.day.localeCompare(right.day) || left.startMinute - right.startMinute || left.id.localeCompare(right.id)), [blockQuery.data]);
    const shownBlocks = allBlocks.filter(block => !filter.characterId || block.characterId === filter.characterId);

    const regions = useMemo(() => new Map(directory.data.map(character => [character.id.toString(), character.region.toString()])), [directory.data]);
    const ownRegions = useMemo(() => new Map(directory.data.filter(character => !character.isDemo && String(character.workspaceId) === String(workspaceId))
        .map(character => [String(character.id), String(character.region)])), [directory.data, workspaceId]);
    const scheduleDates = useMemo(() => /^\d{4}-\d{2}-\d{2}$/.test(startDate) ? weekDates(startDate) : [], [startDate]);

    const zoneOk = isValidZone(timeZone);
    const dateOk = /^\d{4}-\d{2}-\d{2}$/.test(startDate) && !Number.isNaN(new Date(`${startDate}T00:00:00Z`).getTime());
    const ready = timers.isSuccess && reminders.isSuccess && mail.isSuccess && directory.isSuccess &&
        !!tree && !!gold && raids.isSuccess && resets.isSuccess;

    const week = useMemo(() => {
        if (!zoneOk || !dateOk) return undefined;
        const regions = new Set(directory.data.map(character => character.region.toString()));
        const known = resets.data.filter(reset => regions.has(reset.region.toString()));
        const nameOf = (id?: string) => characters.nameOf(id);
        const goals = forActiveGoalOwners(
            [...(tree?.goals.map(treeGoalProgress) ?? []), ...(gold?.goals.map(goldGoalProgress) ?? [])],
            new Set(directory.data
                .filter(owner => owner.workspaceId.toString() === workspaceId.toString())
                .map(owner => owner.id.toString())));
        const deadlines = goalWeekItems(goals, nameOf, filter.characterId, text, goalStates, locale);
        return buildWeek(
            startDate,
            timeZone,
            agendaItems
                .filter(item => item.type !== 'goldGoal' && (!filter.characterId || item.characterId === filter.characterId)),
            known.length > 0 ? known : resets.data,
            raids.data.filter(plan => plan.workspaceId.toString() === workspaceId.toString()),
            nameOf, text, locale, deadlines);
    }, [text, locale, zoneOk, dateOk, startDate, timeZone, agendaItems, raids.data, tree, gold, goalStates,
        resets.data, directory.data, now, characters, workspaceId, filter.characterId]);

    const summary = (() => {
        if (!week) return undefined;
        const prepOf = (item: WeekItem) => item.raidPlanId ? prepByPlan.get(item.raidPlanId) : undefined;
        const line = (item: WeekItem, showDate?: boolean) => `- ${itemLine(item, timeZone, locale, text, prepOf(item), showDate)}`;
        return [
            text.week.sevenDays,
            ...(week.earlier.length > 0 ? [text.week.before, ...week.earlier.map(item => line(item, true))] : []),
            ...week.days.flatMap(day => [
                dayTitle(day.date, locale),
                ...day.groups.flatMap(group => [`  ${group.title}`, ...group.items.map(item => `  ${line(item)}`)]),
                ...shownBlocks.filter(block => block.day === day.date).map(block => `  - ${plannedBlockLine(block, characters.nameOf(block.characterId), text.week.plan, locale)}`),
            ]),
            ...(week.unknown.length > 0 ? [text.week.noKnownTime, ...week.unknown.map(item => `- ${item.ownerTitle} · ${item.title} · ${item.sourceLabel} · ${item.statusLabel}`)] : []),
        ].join('\n');
    })();

    const exportWeek = () => {
        // Without the planned blocks the file would silently leave the plan out.
        if (!blockQuery.isSuccess || blockQuery.isPerforming) return;
        if (!week) return;
        try {
            downloadWeekCalendar(week, new Date(), shownBlocks, text.week.plan.calendarDescription);
            setExportFailed(false);
        } catch {
            setExportFailed(true);
        }
    };

    return (
        <>
            <div role='alert'><Message severity='info' text={text.week.note} live={false} /></div>
            <AboutNumbers summary={text.week.aboutLabel}>{text.week.noteDetails}</AboutNumbers>
            <Surface as='section' aria-labelledby='week-title' className='agenda-panel'>
                <h2 id='week-title' className='agenda-heading'>{text.week.sevenDays}</h2>
                <CharacterFilterSelect characters={characters} filter={filter} />
                {(!trees.isAuthorized || !goldGoals.isAuthorized) && <div role='alert'><Message severity='warn' text={text.week.goalsUnauthorized} live={false} /></div>}
                {[trees, goldGoals].some(result => result.isAuthorized && !result.isSuccess && !result.isPerforming) &&
                    <div role='alert'><Message severity='error' text={text.week.goalsFailed} live={false} /></div>}
                {!equipment.isAuthorized && <div role='alert'><Message severity='warn' text={text.page.equipmentUnauthorized} live={false} /></div>}
                {equipment.isAuthorized && !equipment.isSuccess && !equipment.isPerforming && <div role='alert'><Message severity='error' text={text.page.equipmentFailed} live={false} /></div>}
                {filter.characterId && <span className='agenda-caption agenda-secondary'>{text.week.sharedNote}</span>}
                <div className='agenda-fields agenda-fields--wide'>
                    <div className='labeled-field'>
                        <label htmlFor={startDateId}>{text.week.startDate}</label>
                        <input id={startDateId} type='date' value={startDate} onChange={event => setStartDate(event.target.value)}
                            aria-invalid={!dateOk || undefined} aria-describedby={dateOk ? undefined : `${startDateId}-error`} />
                        {!dateOk && <small id={`${startDateId}-error`} className='labeled-field__error' role='alert'>{text.week.dateInvalid}</small>}
                    </div>
                    <LabeledTextInput label={text.week.timeZone} value={timeZone} onChange={next => setTimeZone(next.trim())}
                        help={zoneOk ? text.week.timeZoneHint : undefined} error={zoneOk ? undefined : text.week.timeZoneInvalid} />
                </div>
                {!blockQuery.isPerforming && (!blockQuery.isAuthorized || !blockQuery.isSuccess) && <div role='alert'><Message severity='error' text={text.week.plan.loadFailed} live={false} /></div>}
                {week && (
                    <QueryState
                        isReady={timers.isReady && reminders.isReady && raids.isReady && resets.isReady}
                        isPerforming={timers.isPerforming || reminders.isPerforming || raids.isPerforming || resets.isPerforming}
                        hasData={timers.hasData && reminders.hasData && raids.hasData && resets.hasData}
                        isAuthorized={timers.isAuthorized && reminders.isAuthorized && raids.isAuthorized && resets.isAuthorized}
                        isSuccess={timers.isSuccess && reminders.isSuccess && raids.isSuccess && resets.isSuccess}
                        isEmpty={false}
                        emptyMessage=''>
                        {resets.data.some(reset => !reset.isVerified) && (
                            <div role='alert'><Message severity='warn' text={text.week.placeholderResets} live={false} /></div>
                        )}
                        {week.earlier.length > 0 && (
                            <section aria-label={text.week.before} className='agenda-day'>
                                <h3 className='agenda-heading agenda-heading--sub'>{text.week.before}</h3>
                                {week.earlier.map(item => <WeekRow key={item.key} item={item} timeZone={timeZone} prep={item.raidPlanId ? prepByPlan.get(item.raidPlanId) : undefined} showDate />)}
                            </section>
                        )}
                        {week.days.map(day => (
                            <section key={day.date} aria-label={dayTitle(day.date, locale)} className='agenda-day'>
                                <h3 className='agenda-heading agenda-heading--sub'>{dayTitle(day.date, locale)}</h3>
                                {day.groups.length === 0 && !shownBlocks.some(block => block.day === day.date) &&
                                    <p className='agenda-text agenda-text--small agenda-secondary'>{text.week.nothing}</p>}
                                {day.groups.map(group => (
                                    <div key={group.key} className='agenda-indent'>
                                        <h4 className='agenda-heading agenda-heading--minor agenda-secondary'>{group.title}</h4>
                                        {group.items.map(item => <WeekRow key={item.key} item={item} timeZone={timeZone} prep={item.raidPlanId ? prepByPlan.get(item.raidPlanId) : undefined} />)}
                                    </div>
                                ))}
                                {shownBlocks.some(block => block.day === day.date) && (
                                    <div className='agenda-indent'>
                                        <h4 className='agenda-heading agenda-heading--minor agenda-secondary'>{text.week.plan.dayHeading}</h4>
                                        {shownBlocks.filter(block => block.day === day.date).map(block =>
                                            <PlannedBlockRow key={block.id} block={block} quiet={quiet} ownerTitle={characters.nameOf(block.characterId)} />)}
                                    </div>
                                )}
                            </section>
                        ))}
                        {week.unknown.length > 0 && (
                            <section aria-label={text.week.noKnownTime} className='agenda-day'>
                                <h3 className='agenda-heading agenda-heading--sub'>{text.week.noKnownTime}</h3>
                                {week.unknown.map(item => (
                                    <p key={item.key} className='agenda-text agenda-text--small'>{item.ownerTitle} · {item.title} · {item.sourceLabel} · {item.statusLabel}</p>
                                ))}
                            </section>
                        )}
                    </QueryState>
                )}
            </Surface>
            <Surface as='section' aria-label={text.week.toolsLabel} className='agenda-panel'>
                {zoneOk && dateOk && (
                    <WeekPlanner key={editing?.revision ?? partyDraftKey ?? 0} initialDraft={editing?.draft ?? partyDraft} saved={saved.candidates} sourcesFailed={saved.sourcesFailed} workspaceId={workspaceId} dates={weekDates(startDate)} today={dateInZone(now, timeZone)}
                        blocks={allBlocks} quiet={quiet} characters={characters} />
                )}
                <PlayReceiptsPanel workspaceId={workspaceId} now={now} timeZone={zoneOk ? timeZone : browserZone()} />
                {zoneOk && dateOk && (
                    <GoalSchedulePanel onEdit={editProposal} saved={saved.candidates} items={agendaItems} raids={raids.data} workspaceId={workspaceId} dates={scheduleDates} timeZone={timeZone} now={now}
                        blocks={allBlocks} blocksLoaded={saved.loaded && [timers, mail, trees, goldGoals, raids, directory, resets, delivery, blockQuery].every(query => query.isSuccess && query.isAuthorized && !query.isPerforming)} quiet={quiet} characters={characters} goals={tree?.goals ?? noGoals} goldGoals={gold?.goals ?? noGoldGoals}
                        timers={timers.data} resets={resets.data} regions={regions} prep={prepWindows} />
                )}
                <WeekLevelingTargets workspaceId={workspaceId} characterId={filter.characterId} now={now} zone={zoneOk ? timeZone : undefined} />
                {!isDemo && <AgendaCalendarExport snapshot={{ workspaceId: String(workspaceId), regions: ownRegions,
                    resets: resets.isAuthorized && resets.isSuccess ? resets.data : [], items: agendaItems,
                    blocks: blockQuery.data, windows: prepWindows.windows, now }}
                    sources={{ reminder: [reminders, directory], cooldown: [timers, directory], lockout: [timers, directory, resets],
                        mail: [mail, directory], block: [blockQuery, directory], prep: [prepWindows.result] }} />}
                <WeekSection title={text.week.exportTitle}>
                    <ExportNotice audience={ExportAudience.Private} />
                    <div><Button variant='outline' disabled={!week || !ready || !blockQuery.isSuccess || blockQuery.isPerforming} onClick={exportWeek}>{text.week.download}</Button></div>
                    <PrintActions audience={ExportAudience.Private} text={summary} />
                    {exportFailed && <div role='alert'><Message severity='error' text={text.week.exportFailed} live={false} /></div>}
                </WeekSection>
            </Surface>
        </>
    );
};

export const WeekPage = () => {
    const text = useTranslation(agendaText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <section className='agenda-stack agenda-stack--loose'>
            <h1 className='agenda-title'>{text.week.title}</h1>
            <AgendaSectionNav active='week' />
            {selected
                ? <Week key={selected.id.toString()} workspaceId={selected.id} isDemo={selected.isDemo} />
                : <p className='agenda-text agenda-secondary'>{isLoading ? text.page.loading : text.page.noWorkspace}</p>}
        </section>
    );
};
