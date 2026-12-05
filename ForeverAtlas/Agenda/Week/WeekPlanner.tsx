// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Chip, MenuItem, TextField, Typography } from '@mui/material';
import { PlaceWeekBlock } from '../WeekPlan/Placing/Placing';
import { MoveWeekBlock } from '../WeekPlan/Moving/Moving';
import { RemoveWeekBlock } from '../WeekPlan/Removing/Removing';
import { PlanHistory, RecommendationsForPlan } from '../../Today/Sessions/Generate/Generate';
import { todayText } from '../../Today/todayText';
import { SavedPlansInWorkspace } from '../../Workshop/Production/Listing/Listing';
import { planProgress } from '../../Workshop/Production/Listing/planProgress';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { fillTemplate } from '../../Localization/fillTemplate';
import { agendaText } from '../agendaText';
import {
    blockKinds, clockTime, inputToMinute, isDay, maximumBlockMinutes, maximumBlockTitle, minimumBlockMinutes, minuteToInput,
    overlapsQuietHours, PlannedBlock, QuietHours, suggestPlacement,
} from './weekPlan';

type PlanText = ReturnType<typeof agendaText.forLocale>['week']['plan'];
type BlockKind = typeof blockKinds[number];

const placeholderWorkshopMinutes = 30;
const sourceText = (source: string, text: PlanText): string =>
    source === 'today-plan' ? text.sources.todayPlan : source === 'workshop-plan' ? text.sources.workshopPlan
        : source === 'goal-schedule' ? text.sources.goalSchedule : text.sources.manual;
const kindText = (kind: string, text: PlanText): string => text.kinds[(blockKinds as readonly string[]).includes(kind) ? kind as BlockKind : 'other'];
const minutesOf = (value: string): number | undefined => {
    const minutes = Number(value);
    return /^\d+$/.test(value) && minutes >= minimumBlockMinutes && minutes <= maximumBlockMinutes ? minutes : undefined;
};
const shortDay = (date: string, locale: string): string =>
    new Intl.DateTimeFormat(locale, { weekday: 'short', month: 'short', day: 'numeric', timeZone: 'UTC' }).format(new Date(`${date}T00:00:00Z`));

/** A planned block as one plain-text line, worded like the row on screen. */
export const plannedBlockLine = (block: PlannedBlock, ownerTitle: string, text: PlanText, locale: string): string =>
    `${block.title} · ${ownerTitle} · ${fillTemplate(text.row, {
        kind: kindText(block.kind, text),
        start: clockTime(block.startMinute, locale),
        end: clockTime(block.startMinute + block.minutes, locale),
        minutes: block.minutes,
        source: sourceText(block.source, text),
    })} · ${text.status}`;

/** One planned block on its day, with the player's own move and remove actions. It never reads as done or confirmed. */
export const PlannedBlockRow = ({ block, quiet, ownerTitle }: { block: PlannedBlock; quiet?: QuietHours; ownerTitle: string }) => {
    const { week: { plan: text } } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [move] = MoveWeekBlock.use();
    const [remove] = RemoveWeekBlock.use();
    const runner = useCommandRunner();
    const [editing, setEditing] = useState(false);
    const [day, setDay] = useState(block.day);
    const [start, setStart] = useState(minuteToInput(block.startMinute));
    const [length, setLength] = useState(String(block.minutes));
    const startMinute = inputToMinute(start);
    const minutes = minutesOf(length);
    const valid = isDay(day) && startMinute !== undefined && minutes !== undefined;

    const edit = () => {
        setDay(block.day);
        setStart(minuteToInput(block.startMinute));
        setLength(String(block.minutes));
        setEditing(true);
    };
    const save = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            move.weekBlockId = Guid.parse(block.id) as never;
            move.day = day;
            move.startMinute = startMinute!;
            move.minutes = minutes!;
            return move.execute();
        }, text.saveFailed);
        if (done) setEditing(false);
    };
    const drop = () => runner.run(() => {
        remove.weekBlockId = Guid.parse(block.id) as never;
        return remove.execute();
    }, text.saveFailed);

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', py: 0.5 }}>
            <Chip size='small' variant='outlined' color='info' label={text.status} sx={{ minWidth: { sm: 110 } }} />
            <Box sx={{ flexGrow: 1, minWidth: { xs: 0, sm: 220 }, overflowWrap: 'anywhere' }}>
                <Typography>{block.title}</Typography>
                <Typography variant='caption' color='text.secondary' component='div'>
                    {ownerTitle} · {fillTemplate(text.row, {
                        kind: kindText(block.kind, text),
                        start: clockTime(block.startMinute, locale),
                        end: clockTime(block.startMinute + block.minutes, locale),
                        minutes: block.minutes,
                        source: sourceText(block.source, text),
                    })}
                </Typography>
            </Box>
            {overlapsQuietHours(quiet, block.day, block.startMinute, block.minutes) &&
                <Chip size='small' variant='outlined' color='warning' label={text.quietOverlap} />}
            {!editing && <Button size='small' disabled={runner.busy} onClick={edit}>{text.move}</Button>}
            {!editing && <Button size='small' color='inherit' disabled={runner.busy} onClick={drop}>{text.remove}</Button>}
            {editing && (
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', width: '100%' }}>
                    <TextField size='small' type='date' label={text.form.day} value={day} onChange={event => setDay(event.target.value)}
                        error={!isDay(day)} slotProps={{ inputLabel: { shrink: true } }} />
                    <TextField size='small' type='time' label={text.form.start} value={start} onChange={event => setStart(event.target.value)}
                        error={startMinute === undefined} slotProps={{ inputLabel: { shrink: true } }} />
                    <TextField size='small' label={text.form.minutes} value={length} onChange={event => setLength(event.target.value.trim())}
                        error={minutes === undefined} helperText={minutes === undefined ? text.form.minutesInvalid : undefined}
                        slotProps={{ htmlInput: { inputMode: 'numeric' } }} sx={{ width: 110 }} />
                    <Button size='small' variant='contained' disabled={runner.busy || !valid} onClick={save}>{text.save}</Button>
                    <Button size='small' disabled={runner.busy} onClick={() => setEditing(false)}>{text.cancel}</Button>
                </Box>
            )}
            {runner.error && <Alert severity='error' sx={{ width: '100%' }}>{runner.error}</Alert>}
        </Box>
    );
};

interface Candidate {
    key: string;
    kind: BlockKind;
    title: string;
    minutes: number;
    source: string;
    sourceId: string;
    characterId?: string;
    reason: string;
}

interface Draft {
    kind: BlockKind;
    title: string;
    characterId: string;
    day: string;
    start: string;
    minutes: string;
    source: string;
    sourceId?: string;
    reason?: string;
}

interface WeekPlannerProps {
    workspaceId: Guid;
    /** The seven shown dates. */
    dates: string[];
    /** Today's date in the zone the week is shown in. */
    today: string;
    /** Every planned block of the workspace, not only the filtered ones, so suggestions see the whole plan. */
    blocks: PlannedBlock[];
    quiet?: QuietHours;
    characters: CharacterNames;
    now: Date;
}

/**
 * Lets the player put blocks on the shown days (ADR 0158). Saved Today and Workshop plans are offered as things to
 * place, each with the reason it is offered and a suggested slot; nothing is placed until the player does it.
 */
export const WeekPlanner = ({ workspaceId, dates, today, blocks, quiet, characters, now }: WeekPlannerProps) => {
    const { week: { plan: text } } = useTranslation(agendaText);
    const { kind: todayKinds } = useTranslation(todayText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [place] = PlaceWeekBlock.use();
    const runner = useCommandRunner();
    const [history] = PlanHistory.use({ workspaceId });
    const latest = useMemo(() => {
        const superseded = new Set(history.data.map(plan => String(plan.supersedesPlanId ?? '')));
        return history.data.filter(plan => !superseded.has(String(plan.id)))
            .sort((left, right) => new Date(right.evaluatedAt).getTime() - new Date(left.evaluatedAt).getTime())[0];
    }, [history.data]);
    const [recommendations] = RecommendationsForPlan.when(!!latest).use(latest ? { workspaceId, planId: latest.id as never } : undefined);
    const [workshop] = SavedPlansInWorkspace.use({ workspaceId });

    const emptyDraft = (): Draft => ({ kind: 'farm', title: '', characterId: '', day: dates.includes(today) ? today : dates[0], start: '19:00', minutes: '60', source: 'manual' });
    const [draft, setDraft] = useState<Draft>(emptyDraft);
    const set = (change: Partial<Draft>) => setDraft(current => ({ ...current, ...change }));

    const candidates = useMemo((): Candidate[] => {
        const placed = new Set(blocks.map(block => block.sourceId).filter(Boolean));
        const fromToday: Candidate[] = !latest ? [] : latest.steps.flatMap((step): Candidate[] => {
            const recommendation = recommendations.data.find(row => String(row.id) === String(step.recommendationId));
            const kind: BlockKind | undefined = recommendation?.kind === 'farm' ? 'farm' : recommendation?.kind === 'craft' ? 'craft' : undefined;
            if (!recommendation || !kind) return [];
            const expired = new Date(latest.validUntil) <= now;
            return [{
                key: `today:${step.recommendationId}`,
                kind,
                title: fillTemplate(text.todayTitle, { kind: todayKinds[kind], activity: step.activityKey }).slice(0, maximumBlockTitle),
                minutes: Math.min(maximumBlockMinutes, Math.max(minimumBlockMinutes, step.minutes)),
                source: 'today-plan',
                sourceId: String(step.recommendationId),
                characterId: recommendation.characterId ? String(recommendation.characterId) : undefined,
                reason: fillTemplate(text.todayReason, { when: new Date(latest.evaluatedAt).toLocaleString(locale), minutes: step.minutes })
                    + (expired ? text.todayExpired : ''),
            }];
        });
        const fromWorkshop: Candidate[] = workshop.data.filter(plan => !plan.isArchived).flatMap((plan): Candidate[] => {
            const progress = planProgress(plan);
            if (progress.total === 0 || progress.checked >= progress.total) return [];
            return [{
                key: `workshop:${plan.id}`,
                kind: 'craft',
                title: fillTemplate(text.workshopTitle, { name: plan.name }).slice(0, maximumBlockTitle),
                minutes: placeholderWorkshopMinutes,
                source: 'workshop-plan',
                sourceId: String(plan.id),
                reason: fillTemplate(text.workshopReason, { open: progress.total - progress.checked, total: progress.total, minutes: placeholderWorkshopMinutes }),
            }];
        });
        return [...fromToday, ...fromWorkshop].filter(candidate => !placed.has(candidate.sourceId));
    }, [blocks, latest, recommendations.data, workshop.data, now, text, todayKinds, locale]);

    const fill = (candidate: Candidate) => {
        const suggestion = suggestPlacement(dates, today, blocks, candidate.minutes, quiet);
        setDraft({
            kind: candidate.kind,
            title: candidate.title,
            characterId: candidate.characterId && characters.options.some(option => option.id === candidate.characterId) ? candidate.characterId : '',
            day: suggestion.day,
            start: minuteToInput(suggestion.startMinute),
            minutes: String(candidate.minutes),
            source: candidate.source,
            sourceId: candidate.sourceId,
            reason: `${candidate.reason} ${fillTemplate(suggestion.noFreeStart ? text.suggestionNoFree : text.suggestion,
                { day: shortDay(suggestion.day, locale), time: clockTime(suggestion.startMinute, locale) })}`,
        });
    };

    const startMinute = inputToMinute(draft.start);
    const minutes = minutesOf(draft.minutes);
    const valid = !!draft.title.trim() && dates.includes(draft.day) && startMinute !== undefined && minutes !== undefined;
    const add = async () => {
        if (!valid) return;
        const done = await runner.run(() => {
            place.workspaceId = workspaceId as never;
            place.characterId = (draft.characterId ? Guid.parse(draft.characterId) : undefined) as never;
            place.kind = draft.kind;
            place.title = draft.title.trim();
            place.day = draft.day;
            place.startMinute = startMinute!;
            place.minutes = minutes!;
            place.source = draft.source;
            place.sourceId = (draft.sourceId ? Guid.parse(draft.sourceId) : undefined) as never;
            return place.execute();
        }, text.saveFailed);
        if (done) setDraft(emptyDraft());
    };

    const sourcesFailed = [history, workshop].some(result => !result.isPerforming && (!result.isAuthorized || !result.isSuccess));
    return (
        <Box component='section' aria-labelledby='week-plan-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1, mt: 1 }}>
            <Typography id='week-plan-title' variant='h3' component='h3'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            <Typography variant='caption' color='text.secondary'>
                {quiet?.quietEnabled
                    ? fillTemplate(text.quietSet, { start: clockTime(quiet.startMinute, locale), end: clockTime(quiet.endMinute, locale) })
                    : text.quietNotSet}
            </Typography>
            <Typography variant='subtitle2' component='h4'>{text.candidatesTitle}</Typography>
            <Typography variant='caption' color='text.secondary'>{text.candidatesNote}</Typography>
            {sourcesFailed && <Alert severity='warning'>{text.candidatesFailed}</Alert>}
            {!sourcesFailed && candidates.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noCandidates}</Typography>}
            {candidates.map(candidate => (
                <Box key={candidate.key} sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                    <Box sx={{ flexGrow: 1, minWidth: { xs: 0, sm: 220 }, overflowWrap: 'anywhere' }}>
                        <Typography>{candidate.title}</Typography>
                        <Typography variant='caption' color='text.secondary' component='div'>
                            {characters.nameOf(candidate.characterId)} · {candidate.reason}
                        </Typography>
                    </Box>
                    <Button size='small' variant='outlined' onClick={() => fill(candidate)}>{text.use}</Button>
                </Box>
            ))}
            {draft.reason && <Alert severity='info'>{draft.reason}</Alert>}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', '& > .MuiTextField-root, & > .MuiButton-root': { width: { xs: '100%', sm: 'auto' } } }}>
                <TextField select size='small' label={text.form.kind} value={draft.kind} onChange={event => set({ kind: event.target.value as BlockKind })} sx={{ minWidth: 150 }}>
                    {blockKinds.map(kind => <MenuItem key={kind} value={kind}>{text.kinds[kind]}</MenuItem>)}
                </TextField>
                <TextField size='small' label={text.form.title} value={draft.title} onChange={event => set({ title: event.target.value })}
                    sx={{ flexGrow: 1, minWidth: 220 }} slotProps={{ htmlInput: { maxLength: maximumBlockTitle } }} />
                <TextField select size='small' label={text.form.character} value={draft.characterId} onChange={event => set({ characterId: event.target.value })} sx={{ minWidth: 170 }}>
                    <MenuItem value=''>{text.form.account}</MenuItem>
                    {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                </TextField>
                <TextField select size='small' label={text.form.day} value={dates.includes(draft.day) ? draft.day : ''} onChange={event => set({ day: event.target.value })} sx={{ minWidth: 150 }}>
                    {dates.map(date => <MenuItem key={date} value={date}>{shortDay(date, locale)}</MenuItem>)}
                </TextField>
                <TextField size='small' type='time' label={text.form.start} value={draft.start} onChange={event => set({ start: event.target.value })}
                    error={startMinute === undefined} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField size='small' label={text.form.minutes} value={draft.minutes} onChange={event => set({ minutes: event.target.value.trim() })}
                    error={minutes === undefined} helperText={minutes === undefined ? text.form.minutesInvalid : undefined}
                    slotProps={{ htmlInput: { inputMode: 'numeric' } }} sx={{ width: 110 }} />
                <Button variant='contained' disabled={runner.busy || !valid} onClick={add}>{text.form.place}</Button>
                <Button disabled={runner.busy} onClick={() => setDraft(emptyDraft())}>{text.form.clear}</Button>
            </Box>
            {valid && startMinute !== undefined && minutes !== undefined && overlapsQuietHours(quiet, draft.day, startMinute, minutes) && <Alert severity='warning'>{text.quietOverlap}</Alert>}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Box>
    );
};
