// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, Chip, Link, TextField, Typography } from '@mui/material';
import { CollectionGoalsInWorkspace } from '../../Collections/Goals/Progress/Progress';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import type { GoldGoalProgress } from '../../Goals/Gold/Progress/Progress';
import { GoalMeasure } from '../../Goals/Tree/GoalMeasure';
import { GoalState } from '../../Goals/Tree/Overview/GoalState';
import { GoalStepKind } from '../../Goals/Tree/Overview/GoalStepKind';
import type { GoalView } from '../../Goals/Tree/goalTreeModel';
import { fillTemplate } from '../../Localization/fillTemplate';
import { PlayWindowsEditor } from '../PlayWindows/Setting/PlayWindowsEditor';
import { PlayWindowsInWorkspace } from '../PlayWindows/Setting/Setting';
import { ResetCadence } from '../Resets/ResetCadence';
import type { RegionalReset } from '../Resets/Upcoming/Upcoming';
import type { WeekBlockDraft } from './WeekPlanner';
import type { Candidate } from './useSavedCandidates';
import { useAgendaCandidates } from './useAgendaCandidates';
import type { AgendaItem } from '../agendaItems';
import type { RaidPlan } from '../../Progression/Raids/Plans/Plans';
import type { AgendaTimer } from '../Timers/Listing/Listing';
import { TimerKind } from '../Timers/TimerKind';
import { TimerSource } from '../Timers/TimerSource';
import { TimerStatus } from '../Timers/TimerStatus';
import { PlaceWeekBlock } from '../WeekPlan/Placing/Placing';
import { agendaText } from '../agendaText';
import {
    quietBlocks, daysBetween, goalScheduleSource, minutesPerDay, offsetInZone, ProposedBlock, proposeSchedule, ScheduledGoal, ScheduleGoal, WeeklyWindow,
} from './goalSchedule';
import { clockTime, minuteToInput, maximumBlockTitle, minimumBlockMinutes, overlapsQuietHours, PlannedBlock, QuietHours } from './weekPlan';

type ScheduleText = ReturnType<typeof agendaText.forLocale>['week']['schedule'];
type BlockKind = 'farm' | 'craft' | 'other';

// Input sanity only: one hundred hours of play for one goal.
const maximumGoalMinutes = 6000;

/** Evidence that a goal's work cannot start yet: a timer or lockout of its character whose label names it. */
interface Evidence {
    label: string;
    at?: Date;
    /** The ready time is not known, so the next weekly reset of the placeholder schedule stands in for it. */
    viaReset: boolean;
}

interface Estimate {
    minutes: number;
    source: 'farmSessions' | 'collectionBlock';
    sessions?: number;
}

interface GoalDetails {
    activity?: Candidate;
    name: string;
    kind: BlockKind;
    characterId?: string;
    deadline?: Date;
    estimate?: Estimate;
    evidence: Evidence[];
}

interface GoalSchedulePanelProps {
    onEdit: (draft: WeekBlockDraft) => void;
    saved: Candidate[];
    items: readonly AgendaItem[];
    raids: readonly RaidPlan[];
    workspaceId: Guid;
    /** The shown days. */
    dates: string[];
    /** The zone the week is shown in; instants such as deadlines and ready times are read on its wall clock. */
    timeZone: string;
    now: Date;
    /** Every planned block of the workspace. */
    blocks: PlannedBlock[];
    /** The planned blocks were read. Until then the list is not the week, so nothing may be added from the proposal. */
    blocksLoaded: boolean;
    quiet?: QuietHours;
    characters: CharacterNames;
    goals: readonly GoalView[];
    goldGoals: readonly GoldGoalProgress[];
    timers: readonly AgendaTimer[];
    resets: readonly RegionalReset[];
    /** The region of each character, for the reset that applies to it. */
    regions: ReadonlyMap<string, string>;
}

const enteredMinutes = (value: string | undefined): number | undefined => {
    const minutes = Number(value);
    return value && /^\d+$/.test(value) && minutes >= minimumBlockMinutes && minutes <= maximumGoalMinutes ? minutes : undefined;
};

const kindOf = (goal: GoalView): BlockKind => {
    const step = goal.nextSteps[0]?.kind;
    if (step === GoalStepKind.recipe || step === GoalStepKind.productionPlan) return 'craft';
    return step === GoalStepKind.farmRoute || goal.target.measure === GoalMeasure.gold ? 'farm' : 'other';
};

const evidenceOf = (goal: GoalView, characterId: string | undefined, timers: readonly AgendaTimer[], weeklyReset: Date | undefined): Evidence[] => {
    if (!characterId) return [];
    const names = [goal.name, goal.subjectName, ...goal.nextSteps.map(step => step.name)]
        .map(name => name?.trim().toLowerCase() ?? '').filter(name => name.length > 0);
    return timers.flatMap((timer): Evidence[] => {
        const label = timer.label.trim().toLowerCase();
        const named = label.length >= 3 && names.some(name => name.includes(label) || (name.length >= 4 && label.includes(name)));
        if (!named || timer.characterId.toString() !== characterId || timer.supersededByObserved) return [];
        const ready = timer.effectiveReadyAt ?? timer.readyAt;
        if (timer.status === TimerStatus.notReady && ready) return [{ label: timer.label, at: new Date(ready), viaReset: false }];
        if (timer.status !== TimerStatus.unknown) return [];
        // An observed raid lock without a reset time reads as unknown; the weekly reset stands in for it. A manual
        // timer without a ready time says nothing about when, so it is only named.
        const observedLock = timer.source === TimerSource.observed && timer.kind === TimerKind.raidLockout;
        return observedLock && weeklyReset ? [{ label: timer.label, at: weeklyReset, viaReset: true }] : [{ label: timer.label, viaReset: false }];
    });
};

const blockTitle = (name: string, part: number, parts: number, text: ScheduleText): string => {
    if (parts === 1) return name.slice(0, maximumBlockTitle);
    const room = maximumBlockTitle - fillTemplate(text.proposal.part, { title: '', part, parts }).length;
    return fillTemplate(text.proposal.part, { title: name.slice(0, Math.max(room, 0)), part, parts });
};

/**
 * A proposal for when to work on the open goals over the shown days (ADR 0262). It reads what the player stated and
 * what Atlas already holds, explains its order, and places nothing: the player adds a proposed block to the week,
 * where it is an ordinary planned block.
 */
export const GoalSchedulePanel = ({ onEdit, saved, items, raids, workspaceId, dates, timeZone, now, blocks, blocksLoaded, quiet, characters, goals, goldGoals, timers, resets, regions }: GoalSchedulePanelProps) => {
    const { week: { schedule: text, plan } } = useTranslation(agendaText);
    const agenda = useAgendaCandidates(workspaceId, items, raids, now, regions, resets, text.activities);
    const activities = [...saved.filter(row => !row.deadline || row.deadline > now), ...agenda.rows];
    const locale = useLocale()?.formatLocale ?? 'en';
    const [availability] = PlayWindowsInWorkspace.use({ workspaceId });
    const [collections] = CollectionGoalsInWorkspace.use({ workspaceId });
    const [place] = PlaceWeekBlock.use();
    const runner = useCommandRunner();
    const [entered, setEntered] = useState<Record<string, string>>({});

    const windows = useMemo((): WeeklyWindow[] => (availability.data[0]?.windows ?? [])
        .map(window => ({ weekday: window.weekday, startMinute: window.startMinute, minutes: window.minutes })), [availability.data]);
    const instant = (at: Date) => new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short', timeZone }).format(at);
    const dayTitle = (day: string) => new Intl.DateTimeFormat(locale, { weekday: 'long', month: 'short', day: 'numeric', timeZone: 'UTC' }).format(new Date(`${day}T00:00:00Z`));

    const details = useMemo(() => {
        const known = new Set(characters.options.map(option => option.id));
        const targets = collections.data[0]?.targets ?? [];
        const all = new Map(goals.map((goal): [string, GoalDetails] => {
            const stepCharacter = goal.nextSteps.find(step => step.characterId)?.characterId?.toString();
            const owner = goal.owners.length === 1 ? goal.owners[0].toString() : undefined;
            const characterId = [stepCharacter, owner].find(id => id && known.has(id));
            const farm = goal.target.measure === GoalMeasure.gold
                ? goldGoals.find(gold => gold.goalId.toString() === goal.target.goldGoalId?.toString())?.farmEstimate : undefined;
            const target = goal.target.measure === GoalMeasure.collection
                ? targets.find(entry => entry.kind === goal.target.collectionKind && Number(entry.collectibleId) === Number(goal.target.collectibleId)) : undefined;
            const estimate: Estimate | undefined = farm?.activeHoursToTarget != null && farm.activeHoursToTarget > 0
                ? { minutes: Math.ceil(farm.activeHoursToTarget * 60), source: 'farmSessions', sessions: farm.sessionCount }
                : target && !target.manuallyAcquiredAt ? { minutes: target.blockMinutes, source: 'collectionBlock' } : undefined;
            const region = characterId ? regions.get(characterId) : undefined;
            const weeklyReset = resets.find(reset => reset.cadence === ResetCadence.weekly && reset.region.toString() === region)?.nextAt;
            return [goal.goalId.toString(), {
                name: goal.name,
                kind: kindOf(goal),
                characterId,
                deadline: goal.deadline ? new Date(goal.deadline) : undefined,
                estimate,
                evidence: evidenceOf(goal, characterId, timers, weeklyReset ? new Date(weeklyReset) : undefined),
            }];
        }));
        for (const activity of activities) all.set(activity.key, { activity, name: activity.title, kind: activity.kind,
            characterId: activity.characterId, deadline: activity.deadline, evidence: [] });
        return all;
    }, [activities, goals, goldGoals, collections.data, timers, resets, regions, characters.options]);

    const schedule = useMemo((): ScheduledGoal[] => {
        if (dates.length === 0) return [];
        const offset = (at: Date) => offsetInZone(at, timeZone, dates[0]);
        const start = offset(now);
        const scheduleGoals = Array.from(details, ([id, detail], index): ScheduleGoal => {
            const goal = detail.activity ? undefined : goals[index];
            const activity = detail.activity;
            const own = blocks
                .filter(block => block.source === (activity?.source ?? goalScheduleSource) && block.sourceId === (activity?.sourceId ?? id))
                .map(block => ({ minutes: block.minutes, to: daysBetween(dates[0], block.day) * minutesPerDay + block.startMinute + block.minutes }))
                .filter(block => block.to > start);
            const held = detail.evidence.filter(evidence => evidence.at).map(evidence => offset(evidence.at!));
            return {
                id,
                index,
                finished: goal?.state === GoalState.reached || goal?.state === GoalState.markedDone,
                parentId: goal?.parentId?.toString(),
                dependsOn: goal?.dependsOn.map(dependency => dependency.toString()) ?? [],
                deadline: detail.deadline && Number.isFinite(detail.deadline.getTime()) ? offset(detail.deadline) : undefined,
                minutes: enteredMinutes(entered[id]) ?? activity?.minutes ?? detail.estimate?.minutes,
                plannedMinutes: own.reduce((sum, block) => sum + block.minutes, 0),
                plannedUntil: own.length > 0 ? Math.max(...own.map(block => block.to)) : undefined,
                expires: activity?.deadline ? offset(activity.deadline) : undefined,
                notBefore: activity?.readyAt ? offset(activity.readyAt) : held.length > 0 ? Math.max(...held) : undefined,
            };
        });
        return proposeSchedule({ dates, now: start, windows, taken: [...blocks, ...quietBlocks(dates, quiet)], goals: scheduleGoals });
    }, [dates, timeZone, now, goals, details, blocks, entered, windows, quiet]);

    const nameOf = (id: string) => details.get(id)?.name ?? '';
    const names = (ids: readonly string[]) => ids.map(id => `“${nameOf(id)}”`).join(', ');

    /** Why the goal sits where it does, as the rules that applied to it, in the order they applied. */
    const why = (entry: ScheduledGoal): string => {
        const detail = details.get(entry.goal.id)!;
        const neededBy = entry.neededById ? details.get(entry.neededById) : undefined;
        return [
            fillTemplate(text.why.rank, { rank: entry.rank }),
            entry.basis === 'ownDeadline' && detail.deadline ? fillTemplate(text.why.ownDeadline, { when: instant(detail.deadline) }) : '',
            entry.basis === 'neededBy' && neededBy?.deadline ? fillTemplate(text.why.neededBy, { goal: neededBy.name, when: instant(neededBy.deadline) }) : '',
            detail.activity ? durationHelp(entry) : '',
            detail.activity?.readyAt ? fillTemplate(text.activities.after, { when: instant(detail.activity.readyAt) }) : '',
            detail.activity ? text.activities.slot : '',
            entry.basis === 'tree' && !detail.activity ? text.why.tree : '',
            entry.after.length > 0 ? fillTemplate(text.why.after, { goals: names(entry.after) }) : '',
            ...detail.evidence.filter(evidence => !evidence.at || evidence.at > now).map(evidence => !evidence.at
                ? fillTemplate(text.why.timerUnknown, { label: evidence.label })
                : fillTemplate(evidence.viaReset ? text.why.reset : text.why.timer, { label: evidence.label, when: instant(evidence.at) })),
            entry.late ? text.why.late : '',
            entry.missingMinutes > 0 && entry.blocks.length > 0 ? fillTemplate(text.why.partial, { minutes: entry.missingMinutes }) : '',
        ].filter(Boolean).join(' ');
    };

    const proposed = schedule.flatMap(entry => entry.blocks.map((block, index) => ({
        block,
        entry,
        title: blockTitle(nameOf(entry.goal.id), index + 1, entry.blocks.length, text),
    }))).sort((left, right) => left.block.day.localeCompare(right.block.day) || left.block.startMinute - right.block.startMinute);
    type Proposal = typeof proposed[number];
    const unplaced = schedule.filter(entry => entry.blocks.length === 0);
    const unplacedReason = (entry: ScheduledGoal): string => {
        switch (entry.status) {
            case 'unknownDuration': return text.unplaced.unknownDuration;
            case 'waiting': return fillTemplate(text.unplaced.waiting, { goals: names(entry.blockedBy) });
            case 'alreadyPlanned': return text.unplaced.alreadyPlanned;
            case 'loop': return text.unplaced.loop;
            default: return text.unplaced.noRoom;
        }
    };

    const inputsLoaded = blocksLoaded && agenda.loaded && availability.isSuccess && collections.isSuccess;
    const edit = ({ entry, block, title }: Proposal) => {
        const detail = details.get(entry.goal.id)!;
        onEdit({ title, kind: detail.kind, characterId: detail.characterId ?? '', day: block.day,
            start: minuteToInput(block.startMinute), minutes: String(block.minutes), source: detail.activity?.source ?? goalScheduleSource,
            sourceId: detail.activity?.sourceId ?? entry.goal.id, reason: why(entry) });
    };
    const add = (list: Proposal[]) => {
        if (list.length === 0 || !inputsLoaded) return;
        void runner.run(async () => {
            let outcome: Awaited<ReturnType<typeof place.execute>> | undefined;
            for (const { block, entry, title } of list) {
                const detail = details.get(entry.goal.id)!;
                place.workspaceId = workspaceId as never;
                place.characterId = (detail.characterId ? Guid.parse(detail.characterId) : undefined) as never;
                place.kind = detail.kind;
                place.title = title;
                place.day = block.day;
                place.startMinute = block.startMinute;
                place.minutes = block.minutes;
                place.source = detail.activity?.source ?? goalScheduleSource;
                place.sourceId = Guid.parse(detail.activity?.sourceId ?? entry.goal.id) as never;
                outcome = await place.execute();
                if (!outcome.isSuccess) break;
            }
            return outcome!;
        }, text.proposal.addFailed);
    };

    const durationHelp = (entry: ScheduledGoal): string => {
        const activity = details.get(entry.goal.id)?.activity;
        if (activity) return `${activity.reason} · ${fillTemplate(text.activities.estimate, { minutes: activity.minutes })}`;
        const { estimate } = details.get(entry.goal.id)!;
        const source = !estimate ? text.durations.unknown
            : estimate.source === 'farmSessions'
                ? fillTemplate(text.durations.fromFarmSessions, { sessions: estimate.sessions ?? 0, minutes: estimate.minutes })
                : fillTemplate(text.durations.fromCollection, { minutes: estimate.minutes });
        return entry.goal.plannedMinutes > 0 ? `${source} ${fillTemplate(text.durations.planned, { minutes: entry.goal.plannedMinutes })}` : source;
    };
    const blockTime = (block: ProposedBlock) => fillTemplate(text.proposal.time, {
        start: clockTime(block.startMinute, locale), end: clockTime(block.startMinute + block.minutes, locale), minutes: block.minutes,
    });

    return (
        <Box component='section' aria-labelledby='goal-schedule-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1, mt: 1 }}>
            <Typography id='goal-schedule-title' variant='h3' component='h3'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.rules}</Typography>
            <Link component={RouterLink} to='/goals' sx={{ alignSelf: 'flex-start' }}>{text.goalsLink}</Link>
            {!availability.isPerforming && (!availability.isAuthorized || !availability.isSuccess) && <Alert severity='error'>{text.windows.loadFailed}</Alert>}
            {!inputsLoaded && <Alert severity="info">{text.activities.loading}</Alert>}
            <PlayWindowsEditor workspaceId={workspaceId} saved={windows} />

            {schedule.length === 0 && <Typography variant='body2' color='text.secondary'>{text.proposal.noGoals}</Typography>}
            {schedule.length > 0 && (
                <Box component='section' aria-labelledby='goal-durations-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                    <Typography id='goal-durations-title' variant='subtitle2' component='h4'>{text.durations.title}</Typography>
                    <Typography variant='caption' color='text.secondary'>{text.durations.note}</Typography>
                    {schedule.map(entry => {
                        const id = entry.goal.id;
                        const value = entered[id] ?? '';
                        return (
                            <Box key={id} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                                <Box sx={{ flexGrow: 1, minWidth: { xs: 0, sm: 220 }, overflowWrap: 'anywhere' }}>
                                    <Typography>{nameOf(id)}</Typography>
                                    <Typography variant='caption' color='text.secondary' component='div'>{durationHelp(entry)}</Typography>
                                </Box>
                                <TextField size='small' label={text.durations.minutes} value={value}
                                    placeholder={String(details.get(id)?.activity?.minutes ?? details.get(id)?.estimate?.minutes ?? '')}
                                    onChange={event => setEntered(current => ({ ...current, [id]: event.target.value.trim() }))}
                                    error={!!value && enteredMinutes(value) === undefined}
                                    helperText={value && enteredMinutes(value) === undefined ? text.durations.invalid : undefined}
                                    slotProps={{ htmlInput: { inputMode: 'numeric' }, inputLabel: { shrink: true } }} sx={{ width: 130 }} />
                            </Box>
                        );
                    })}
                </Box>
            )}

            {schedule.length > 0 && (
                <Box component='section' aria-labelledby='goal-proposal-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
                    <Typography id='goal-proposal-title' variant='subtitle2' component='h4'>{text.proposal.title}</Typography>
                    {proposed.length === 0 && <Typography variant='body2' color='text.secondary'>{windows.length === 0 ? text.windows.empty : text.proposal.none}</Typography>}
                    {dates.filter(day => proposed.some(row => row.block.day === day)).map(day => (
                        <Box key={day} sx={{ ml: 1 }}>
                            <Typography variant='subtitle2' component='h5' color='text.secondary'>{dayTitle(day)}</Typography>
                            {proposed.filter(row => row.block.day === day).map(row => (
                                <Box key={`${row.entry.goal.id}:${row.block.startMinute}`} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', py: 0.5 }}>
                                    <Chip size='small' variant='outlined' label={text.proposal.status} sx={{ minWidth: { sm: 110 } }} />
                                    <Box sx={{ flexGrow: 1, minWidth: { xs: 0, sm: 220 }, overflowWrap: 'anywhere' }}>
                                        <Typography>{row.title}</Typography>
                                        <Typography variant='caption' color='text.secondary' component='div'>
                                            {characters.nameOf(details.get(row.entry.goal.id)?.characterId)} · {plan.kinds[details.get(row.entry.goal.id)!.kind]} · {blockTime(row.block)}
                                        </Typography>
                                        <Typography variant='caption' color='text.secondary' component='div'>{why(row.entry)}</Typography>
                                    </Box>
                                    {overlapsQuietHours(quiet, row.block.day, row.block.startMinute, row.block.minutes) &&
                                        <Chip size='small' variant='outlined' color='warning' label={plan.quietOverlap} />}
                                    {row.entry.late && <Chip size='small' variant='outlined' color='warning' label={text.proposal.late} />}
                                    <Button size='small' disabled={runner.busy || !inputsLoaded} onClick={() => edit(row)}>{text.activities.edit}</Button>
                                    <Button size='small' variant='outlined' disabled={runner.busy || !inputsLoaded} onClick={() => add([row])}>{text.proposal.add}</Button>
                                </Box>
                            ))}
                        </Box>
                    ))}
                    {proposed.length > 1 && (
                        <Button variant='contained' size='small' disabled={runner.busy || !inputsLoaded} onClick={() => add(proposed)} sx={{ alignSelf: 'flex-start' }}>
                            {fillTemplate(text.proposal.addAll, { count: proposed.length })}
                        </Button>
                    )}
                    {runner.error && <Alert severity='error'>{runner.error}</Alert>}
                </Box>
            )}

            {unplaced.length > 0 && (
                <Box component='section' aria-labelledby='goal-unplaced-title' sx={{ display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                    <Typography id='goal-unplaced-title' variant='subtitle2' component='h4'>{text.unplaced.title}</Typography>
                    {unplaced.map(entry => (
                        <Typography key={entry.goal.id} variant='body2'>{nameOf(entry.goal.id)} · {unplacedReason(entry)}</Typography>
                    ))}
                </Box>
            )}
        </Box>
    );
};
