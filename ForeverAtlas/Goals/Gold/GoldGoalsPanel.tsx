// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { designText } from '../../Design/designText';
import { RulesetFilterSelect } from '../../Characters/Filter/RulesetFilterSelect';
import { goalsText } from '../goalsText';
import { Alert, Box, Button, Chip, LinearProgress, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { CommandRunner, useCommandRunner } from '../../Farming/useCommandRunner';
import { formatInstant, formatOptionalCopper, formatRate, formatSignedCopper, parseGoldToCopper } from '../../Farming/money';
import { CloseGoldGoal } from './Closing/Closing';
import { GoldFeasibilityNote, useGoldFeasibility } from './Feasibility/GoldFeasibility';
import { GoldGoalFeasibility } from './Feasibility/Feasibility';
import { GoldGoalStatus } from './GoldGoalStatus';
import { GoldGoalProgress, GoldGoalsInWorkspace } from './Progress/Progress';
import { SetGoldGoal } from './Setting/Setting';
import { panelPadding, stackedFormSx } from '../../Design/responsive';

const statusKeys: Record<GoldGoalStatus, 'unknown' | 'reached' | 'overdue' | 'noPace' | 'onTrack' | 'behind' | 'projected'> = {
    [GoldGoalStatus.unknown]: 'unknown',
    [GoldGoalStatus.reached]: 'reached',
    [GoldGoalStatus.overdue]: 'overdue',
    [GoldGoalStatus.noPace]: 'noPace',
    [GoldGoalStatus.onTrack]: 'onTrack',
    [GoldGoalStatus.behind]: 'behind',
    [GoldGoalStatus.projected]: 'projected',
};

const statusColors: Record<GoldGoalStatus, 'default' | 'success' | 'warning' | 'error' | 'info'> = {
    [GoldGoalStatus.unknown]: 'default',
    [GoldGoalStatus.reached]: 'success',
    [GoldGoalStatus.overdue]: 'error',
    [GoldGoalStatus.noPace]: 'default',
    [GoldGoalStatus.onTrack]: 'success',
    [GoldGoalStatus.behind]: 'warning',
    [GoldGoalStatus.projected]: 'info',
};

const pad = (part: number) => String(part).padStart(2, '0');

/** Value of a date input for an instant, in the browser's time zone. */
const toDateInput = (value: Date | string | undefined): string => {
    if (!value) return '';
    const date = new Date(value);
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
};

/** The end of the chosen local day, so a deadline of "the 12th" includes the 12th. */
const fromDateInput = (text: string): Date | undefined => {
    if (!text) return undefined;
    const value = new Date(`${text}T23:59:59`);
    return Number.isNaN(value.getTime()) ? undefined : value;
};

const copperToGoldText = (copper: number): string => {
    const gold = Math.floor(copper / 10000);
    const rest = copper % 10000;
    return rest === 0 ? String(gold) : `${gold}.${String(rest).padStart(4, '0').replace(/0+$/, '')}`;
};

interface Draft {
    goalId?: Guid;
    name: string;
    target: string;
    characterId: string;
    deadline: string;
    paceWindowDays: string;
    dailyMinutes: string;
}

const emptyDraft: Draft = { name: '', target: '', characterId: '', deadline: '', paceWindowDays: '14', dailyMinutes: '' };

const MeasuredFarmPace = ({ farmEstimate, paceWindowDays }: Pick<GoldGoalProgress, 'farmEstimate' | 'paceWindowDays'>) => {
    const { gold: text } = useTranslation(goalsText);
    const format = useMessageFormat();
    const rate = farmEstimate
        ? format.fill(farmEstimate.sessionCount === 1 ? text.farmMeasuredOne : text.farmMeasuredMany, { rate: formatRate(farmEstimate.medianRealizedCopperPerHour, undefined, format.locale), count: farmEstimate.sessionCount })
        : text.farmUnknown;
    const hours = farmEstimate?.activeHoursToTarget;
    return (
        <Typography variant='body2'>
            {format.fill(text.farmPace, { rate, days: paceWindowDays })}
            {hours != null && format.fill(text.farmHours, { hours: format.number(hours) })}
        </Typography>
    );
};

const GoalRow = ({ goal, feasibility, characters, busy, onEdit, onClose }: { goal: GoldGoalProgress; feasibility?: GoldGoalFeasibility; characters: CharacterNames; busy: boolean; onEdit: () => void; onClose: () => void }) => {
    const { gold: text } = useTranslation(goalsText);
    const { evidence } = useTranslation(designText);
    const format = useMessageFormat();
    const locale = format.locale;
    const observed = goal.observedCopper;
    const percent = observed === undefined || observed === null ? undefined : Math.min(100, Math.floor((observed / goal.targetCopper) * 100));
    const scope = goal.characterId ? characters.nameOf(goal.characterId) : text.allCharacters;
    return (
        <Paper variant='outlined' component='li' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.75, listStyle: 'none' }}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                <Typography variant='h6' component='h3'>{goal.name}</Typography>
                <Chip size='small' color={statusColors[goal.status]} label={text[statusKeys[goal.status]] ?? ''} />
                <Typography color='text.secondary'>{scope}</Typography>
            </Box>
            <Typography>
                {format.fill(text.observedOfTarget, { observed: formatOptionalCopper(observed, evidence.unknown, locale), target: formatSignedCopper(goal.targetCopper, false, locale) })}
                {percent !== undefined && format.fill(text.percentSuffix, { percent })}
                {goal.remainingCopper !== undefined && goal.remainingCopper !== null && goal.remainingCopper > 0 && format.fill(text.toGo, { amount: formatSignedCopper(goal.remainingCopper, false, locale) })}
            </Typography>
            {percent !== undefined && <LinearProgress variant='determinate' value={percent} aria-label={format.fill(text.progressLabel, { name: goal.name, percent })} />}
            {goal.characterMissing && <Typography variant='caption' color='text.secondary'>{text.characterMissing}</Typography>}
            {goal.unobservedCharacters > 0 && !goal.characterMissing && (
                <Typography variant='caption' color='text.secondary'>
                    {format.fill(goal.unobservedCharacters === 1 ? text.unobservedOne : text.unobservedMany, { count: goal.unobservedCharacters })}
                </Typography>
            )}
            {goal.oldestGoldObservedAt && <Typography variant='caption' color='text.secondary'>{format.fill(text.oldestObservation, { when: formatRelative(goal.oldestGoldObservedAt, undefined, locale) })}</Typography>}
            <Typography variant='body2'>
                {goal.paceCopperPerDay === undefined || goal.paceCopperPerDay === null
                    ? format.fill(text.paceUnknown, { days: goal.paceWindowDays })
                    : format.fill(goal.paceCashFlows === 1 ? text.paceKnownOne : text.paceKnownMany, { pace: formatSignedCopper(goal.paceCopperPerDay, true, locale), flows: goal.paceCashFlows, days: goal.paceWindowDays })}
                {goal.projectedAt && format.fill(text.projectedAt, { when: formatInstant(goal.projectedAt, undefined, locale) })}
            </Typography>
            <MeasuredFarmPace farmEstimate={goal.farmEstimate} paceWindowDays={goal.paceWindowDays} />
            {goal.deadline && (
                <Typography variant='body2'>
                    {format.fill(text.deadline, { when: formatInstant(goal.deadline, undefined, locale) })}
                    {goal.requiredCopperPerDay !== undefined && goal.requiredCopperPerDay !== null && format.fill(text.needsPerDay, { amount: formatSignedCopper(goal.requiredCopperPerDay, false, locale) })}
                    {goal.requiredCopperPerHour !== undefined && goal.requiredCopperPerHour !== null && format.fill(text.needsPerHour, { rate: formatRate(goal.requiredCopperPerHour, undefined, locale), minutes: goal.dailyMinutes ?? '' })}
                </Typography>
            )}
            {feasibility && <GoldFeasibilityNote feasibility={feasibility} />}
            <Box sx={{ display: 'flex', gap: 1 }}>
                <Button size='small' disabled={busy} onClick={onEdit} aria-label={format.fill(text.editLabel, { name: goal.name })}>{text.edit}</Button>
                <Button size='small' disabled={busy} onClick={onClose} aria-label={format.fill(text.stopLabel, { name: goal.name })}>{text.stopTracking}</Button>
            </Box>
        </Paper>
    );
};

interface GoldGoalListProps {
    workspaceId: string;
    characters: CharacterNames;
    runner: CommandRunner;
    onEdit: (goal: GoldGoalProgress) => void;
}

const GoldGoalList = ({ workspaceId, characters, runner, onEdit }: GoldGoalListProps) => {
    const { gold: text } = useTranslation(goalsText);
    const { evidence } = useTranslation(designText);
    const format = useMessageFormat();
    const [ruleset, setRuleset] = useState<string>();
    const [result] = GoldGoalsInWorkspace.use({ workspaceId: Guid.parse(workspaceId), ruleset });
    const [closeGoal] = CloseGoldGoal.use();
    const overview = result.data?.[0];
    const goals = overview?.goals ?? [];
    // Asked again when a goal, its observed gold or its counted cash flows change, and on the overview's re-evaluation.
    const feasibility = useGoldFeasibility(workspaceId, JSON.stringify([overview?.evaluatedAt, goals.map(goal => [goal.goalId.toString(), goal.targetCopper, goal.characterId?.toString(), goal.deadline, goal.observedCopper, goal.paceCashFlows, goal.paceCopperPerDay, goal.farmEstimate?.sessionCount])]));

    const close = (goal: GoldGoalProgress) => runner.run(() => {
        closeGoal.workspaceId = Guid.parse(workspaceId);
        closeGoal.goalId = goal.goalId;
        return closeGoal.execute();
    }, text.closeFailed);

    const results = (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData && !!overview} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {overview && (
                <>
                    <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                        {overview.containsDemoData && <Chip size='small' variant='outlined' label={text.demoData} />}
                        <Typography>
                            {format.fill(text.observedAcross, { count: overview.charactersInWorkspace, characters: overview.charactersInWorkspace === 1 ? text.characterOne : text.characterMany, gold: formatOptionalCopper(overview.observedAccountCopper, evidence.unknown, format.locale) })}
                            {overview.unobservedCharacters > 0 && format.fill(text.withoutObservation, { count: overview.unobservedCharacters })}
                        </Typography>
                    </Box>
                    {goals.length === 0
                        ? <Typography color='text.secondary'>{ruleset ? text.noRulesetGoals : text.noGoals}</Typography>
                        : (
                            <Box component='ul' sx={{ m: 0, p: 0, display: 'flex', flexDirection: 'column', gap: 1 }}>
                                {goals.map(goal => <GoalRow key={goal.goalId.toString()} goal={goal} feasibility={feasibility.get(goal.goalId.toString())} characters={characters} busy={runner.busy} onEdit={() => onEdit(goal)} onClose={() => close(goal)} />)}
                            </Box>
                        )}
                </>
            )}
        </QueryState>
    );
    return (
        <>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center' }}>
                <RulesetFilterSelect ruleset={ruleset} set={setRuleset} />
                {ruleset && <Typography variant='caption' color='text.secondary'>{text.rulesetFilterNote}</Typography>}
            </Box>
            {results}
        </>
    );
};

interface GoldGoalsPanelProps {
    workspaceId: string;
    characters: CharacterNames;
    formOnly?: boolean;
    initialCharacterId?: string;
    onSaved?: () => void;
}

/**
 * Gold goals of a workspace: a target the player sets, measured against gold observed by imports and paced by the
 * realized ledger. All sums, rates and dates come from the server.
 */
export const GoldGoalsPanel = ({ workspaceId, characters, formOnly = false, initialCharacterId = '', onSaved }: GoldGoalsPanelProps) => {
    const { gold: text } = useTranslation(goalsText);
    const [setGoal] = SetGoldGoal.use();
    const runner = useCommandRunner();
    const [draft, setDraft] = useState<Draft>(() => ({ ...emptyDraft, characterId: initialCharacterId }));

    const targetCopper = parseGoldToCopper(draft.target);
    const windowDays = Number(draft.paceWindowDays);
    const dailyMinutes = draft.dailyMinutes ? Number(draft.dailyMinutes) : undefined;
    const valid = !!draft.name.trim()
        && targetCopper !== undefined && targetCopper > 0
        && Number.isInteger(windowDays) && windowDays >= 1 && windowDays <= 90
        && (dailyMinutes === undefined || (Number.isInteger(dailyMinutes) && dailyMinutes >= 1 && dailyMinutes <= 1440));
    const change = (patch: Partial<Draft>) => setDraft(current => ({ ...current, ...patch }));

    const save = async () => {
        if (!valid || targetCopper === undefined) return;
        const done = await runner.run(() => {
            setGoal.workspaceId = Guid.parse(workspaceId);
            setGoal.goalId = draft.goalId ?? Guid.create();
            setGoal.name = draft.name.trim();
            setGoal.targetCopper = targetCopper;
            setGoal.characterId = draft.characterId ? Guid.parse(draft.characterId) : undefined;
            setGoal.deadline = fromDateInput(draft.deadline);
            setGoal.paceWindowDays = windowDays;
            setGoal.dailyMinutes = dailyMinutes;
            return setGoal.execute();
        }, text.saveFailed);
        if (done) {
            setDraft(emptyDraft);
            onSaved?.();
        }
    };

    const edit = (goal: GoldGoalProgress) => setDraft({
        goalId: goal.goalId,
        name: goal.name,
        target: copperToGoldText(goal.targetCopper),
        characterId: goal.characterId?.toString() ?? '',
        deadline: toDateInput(goal.deadline),
        paceWindowDays: String(goal.paceWindowDays),
        dailyMinutes: goal.dailyMinutes ? String(goal.dailyMinutes) : '',
    });

    const form = (
        <>
            {!formOnly && <Typography variant='h6' component='h3'>{draft.goalId ? text.editTitle : text.setTitle}</Typography>}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', ...stackedFormSx }}>
                <TextField autoFocus={formOnly} size='small' label={text.goalName} value={draft.name} onChange={e => change({ name: e.target.value })} sx={{ minWidth: 200 }} slotProps={{ htmlInput: { maxLength: 80 } }} />
                <TextField size='small' label={text.target} value={draft.target} onChange={e => change({ target: e.target.value })} error={!!draft.target && (targetCopper === undefined || targetCopper <= 0)} helperText={text.targetHelp} sx={{ width: 170 }} />
                <TextField select size='small' label={text.countsGoldOf} value={draft.characterId} onChange={e => change({ characterId: e.target.value })} sx={{ minWidth: 180 }}>
                    <MenuItem value=''>{text.allCharacters}</MenuItem>
                    {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                </TextField>
                <TextField size='small' type='date' label={text.deadlineOptional} value={draft.deadline} onChange={e => change({ deadline: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField size='small' type='number' label={text.paceWindow} value={draft.paceWindowDays} onChange={e => change({ paceWindowDays: e.target.value })} helperText={text.paceWindowHelp} slotProps={{ htmlInput: { min: 1, max: 90 } }} sx={{ width: 170 }} />
                <TextField size='small' type='number' label={text.dailyMinutes} value={draft.dailyMinutes} onChange={e => change({ dailyMinutes: e.target.value })} helperText={text.dailyMinutesHelp} slotProps={{ htmlInput: { min: 1, max: 1440 } }} sx={{ width: 230 }} />
                <Button variant='contained' disabled={runner.busy || !valid} onClick={save}>{draft.goalId ? text.saveChanges : text.setGoal}</Button>
                {draft.goalId && <Button disabled={runner.busy} onClick={() => setDraft(emptyDraft)}>{text.cancel}</Button>}
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </>
    );

    if (formOnly) return form;

    return (
        <Paper variant='outlined' component='section' aria-labelledby='gold-goals-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography id='gold-goals-title' variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <GoldGoalList workspaceId={workspaceId} characters={characters} runner={runner} onEdit={edit} />
            {form}
        </Paper>
    );
};
