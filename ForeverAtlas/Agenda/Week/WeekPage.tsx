// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../Exporting/ExportNotice';
import { useEffect, useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Link as RouterLink, useLocation } from 'react-router-dom';
import { Alert, Box, Button, Chip, Link, Paper, TextField, Typography } from '@mui/material';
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
import { plannedBlockLine, PlannedBlockRow, WeekPlanner, type WeekBlockDraft } from './WeekPlanner';
import { useSavedCandidates } from './useSavedCandidates';
import { GoalSchedulePanel } from './GoalSchedulePanel';
import { WeekLevelingTargets } from './WeekLevelingTargets';
import type { PlannedBlock } from './weekPlan';
import { agendaText } from '../agendaText';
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

const WeekRow = ({ item, timeZone, showDate, prep }: { item: WeekItem; timeZone: string; showDate?: boolean; prep?: string }) => {
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    return (
    <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', py: 0.5 }}>
        <Chip size='small' variant='outlined' color={item.statusTone} label={item.statusLabel} sx={{ minWidth: { sm: 110 } }} />
        <Box sx={{ flexGrow: 1, minWidth: { xs: 0, sm: 220 }, overflowWrap: 'anywhere' }}>
            <Typography sx={item.cancelled ? { textDecoration: 'line-through' } : undefined}>{item.title}</Typography>
            <Typography variant='caption' color='text.secondary' component='div'>
                {item.sourceLabel} · {timeIn(item.at, timeZone, locale, showDate)}
                {item.unverified && text.week.verifyPlaceholder}
                {!item.cancelled && prep && fillTemplate(text.week.prep, { prep })}
            </Typography>
        </Box>
    </Box>
    );
};

const Week = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const args = { workspaceId };
    const now = useNow();
    const { items: agendaItems, timers, reminders, mail, goldGoals, equipment } = useAgendaItems(workspaceId, now);
    const [editing, setEditing] = useState<{ revision: number; draft: WeekBlockDraft }>();
    const editProposal = (draft: WeekBlockDraft) => {
        setEditing(previous => ({ revision: (previous?.revision ?? 0) + 1, draft }));
        requestAnimationFrame(() => document.getElementById('week-block-editor')?.scrollIntoView());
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
    useEffect(() => {
        if (partyDraftKey) document.getElementById('week-block-editor')?.scrollIntoView();
    }, [partyDraftKey]);
    const [exportFailed, setExportFailed] = useState(false);
    const [blockQuery] = WeekBlocksInWorkspace.use(args);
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
            <Alert severity='info'>
                {text.week.note}
            </Alert>
            <Paper variant='outlined' component='section' aria-labelledby='week-title' sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 1 }}>
                <Typography id='week-title' variant='h2' component='h2'>{text.week.sevenDays}</Typography>
                <CharacterFilterSelect characters={characters} filter={filter} />
                {(!trees.isAuthorized || !goldGoals.isAuthorized) && <Alert severity='warning'>{text.week.goalsUnauthorized}</Alert>}
                {[trees, goldGoals].some(result => result.isAuthorized && !result.isSuccess && !result.isPerforming) &&
                    <Alert severity='error'>{text.week.goalsFailed}</Alert>}
                {!equipment.isAuthorized && <Alert severity='warning'>{text.page.equipmentUnauthorized}</Alert>}
                {equipment.isAuthorized && !equipment.isSuccess && !equipment.isPerforming && <Alert severity='error'>{text.page.equipmentFailed}</Alert>}
                {filter.characterId && <Typography variant='caption' color='text.secondary'>{text.week.sharedNote}</Typography>}
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'flex-start', '& > .MuiTextField-root, & > .MuiButton-root': { width: { xs: '100%', sm: 'auto' } } }}>
                    <TextField label={text.week.startDate} type='date' size='small' value={startDate} onChange={event => setStartDate(event.target.value)}
                        error={!dateOk} helperText={dateOk ? undefined : text.week.dateInvalid} slotProps={{ inputLabel: { shrink: true } }} />
                    <TextField label={text.week.timeZone} size='small' value={timeZone} onChange={event => setTimeZone(event.target.value.trim())}
                        error={!zoneOk} helperText={zoneOk ? text.week.timeZoneHint : text.week.timeZoneInvalid} />
                    <ExportNotice audience={ExportAudience.Private} />
                    <Button variant='outlined' disabled={!week || !ready || !blockQuery.isSuccess || blockQuery.isPerforming} onClick={exportWeek}>{text.week.download}</Button>
                </Box>
                <PrintActions audience={ExportAudience.Private} text={summary} />
                {exportFailed && <Typography color='error' role='alert'>{text.week.exportFailed}</Typography>}
                {!blockQuery.isPerforming && (!blockQuery.isAuthorized || !blockQuery.isSuccess) && <Alert severity='error'>{text.week.plan.loadFailed}</Alert>}
                {zoneOk && dateOk && (
                    <WeekPlanner key={editing?.revision ?? partyDraftKey ?? 0} initialDraft={editing?.draft ?? partyDraft} saved={saved.candidates} sourcesFailed={saved.sourcesFailed} workspaceId={workspaceId} dates={weekDates(startDate)} today={dateInZone(now, timeZone)}
                        blocks={allBlocks} quiet={quiet} characters={characters} />
                )}
                <PlayReceiptsPanel workspaceId={workspaceId} now={now} timeZone={zoneOk ? timeZone : browserZone()} />
                {zoneOk && dateOk && (
                    <GoalSchedulePanel onEdit={editProposal} saved={saved.candidates} items={agendaItems} raids={raids.data} workspaceId={workspaceId} dates={scheduleDates} timeZone={timeZone} now={now}
                        blocks={allBlocks} blocksLoaded={saved.loaded && [timers, mail, trees, goldGoals, raids, directory, resets, delivery, blockQuery].every(query => query.isSuccess && query.isAuthorized && !query.isPerforming)} quiet={quiet} characters={characters} goals={tree?.goals ?? noGoals} goldGoals={gold?.goals ?? noGoldGoals}
                        timers={timers.data} resets={resets.data} regions={regions} />
                )}
                <WeekLevelingTargets workspaceId={workspaceId} characterId={filter.characterId} now={now} zone={zoneOk ? timeZone : undefined} />
                {week && (
                    <QueryState
                        isPerforming={timers.isPerforming || reminders.isPerforming || raids.isPerforming || resets.isPerforming}
                        hasData={timers.hasData && reminders.hasData && raids.hasData && resets.hasData}
                        isAuthorized={timers.isAuthorized && reminders.isAuthorized && raids.isAuthorized && resets.isAuthorized}
                        isSuccess={timers.isSuccess && reminders.isSuccess && raids.isSuccess && resets.isSuccess}
                        isEmpty={false}
                        emptyMessage=''>
                        {resets.data.some(reset => !reset.isVerified) && (
                            <Alert severity='warning'>{text.week.placeholderResets}</Alert>
                        )}
                        {week.earlier.length > 0 && (
                            <Box component='section' aria-label={text.week.before} sx={{ mt: 1 }}>
                                <Typography variant='h3' component='h3'>{text.week.before}</Typography>
                                {week.earlier.map(item => <WeekRow key={item.key} item={item} timeZone={timeZone} prep={item.raidPlanId ? prepByPlan.get(item.raidPlanId) : undefined} showDate />)}
                            </Box>
                        )}
                        {week.days.map(day => (
                            <Box key={day.date} component='section' aria-label={dayTitle(day.date, locale)} sx={{ mt: 1 }}>
                                <Typography variant='h3' component='h3'>{dayTitle(day.date, locale)}</Typography>
                                {day.groups.length === 0 && !shownBlocks.some(block => block.day === day.date) &&
                                    <Typography variant='body2' color='text.secondary'>{text.week.nothing}</Typography>}
                                {day.groups.map(group => (
                                    <Box key={group.key} sx={{ ml: 1 }}>
                                        <Typography variant='subtitle2' component='h4' color='text.secondary'>{group.title}</Typography>
                                        {group.items.map(item => <WeekRow key={item.key} item={item} timeZone={timeZone} prep={item.raidPlanId ? prepByPlan.get(item.raidPlanId) : undefined} />)}
                                    </Box>
                                ))}
                                {shownBlocks.some(block => block.day === day.date) && (
                                    <Box sx={{ ml: 1 }}>
                                        <Typography variant='subtitle2' component='h4' color='text.secondary'>{text.week.plan.dayHeading}</Typography>
                                        {shownBlocks.filter(block => block.day === day.date).map(block =>
                                            <PlannedBlockRow key={block.id} block={block} quiet={quiet} ownerTitle={characters.nameOf(block.characterId)} />)}
                                    </Box>
                                )}
                            </Box>
                        ))}
                        {week.unknown.length > 0 && (
                            <Box component='section' aria-label={text.week.noKnownTime} sx={{ mt: 1 }}>
                                <Typography variant='h3' component='h3'>{text.week.noKnownTime}</Typography>
                                {week.unknown.map(item => (
                                    <Typography key={item.key} variant='body2'>{item.ownerTitle} · {item.title} · {item.sourceLabel} · {item.statusLabel}</Typography>
                                ))}
                            </Box>
                        )}
                    </QueryState>
                )}
            </Paper>
        </>
    );
};

export const WeekPage = () => {
    const text = useTranslation(agendaText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{text.week.title}</Typography>
            <Link component={RouterLink} to='/agenda' sx={{ alignSelf: 'flex-start' }}>{text.week.back}</Link>
            {selected
                ? <Week key={selected.id.toString()} workspaceId={selected.id} />
                : <Typography color='text.secondary'>{isLoading ? text.page.loading : text.page.noWorkspace}</Typography>}
        </Box>
    );
};
