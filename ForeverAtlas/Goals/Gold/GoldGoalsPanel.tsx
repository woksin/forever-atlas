// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Chip, LinearProgress, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { formatInstant, formatOptionalCopper, formatRate, formatSignedCopper, parseGoldToCopper } from '../../Farming/money';
import { CloseGoldGoal } from './Closing/Closing';
import { GoldGoalStatus } from './GoldGoalStatus';
import { GoldGoalProgress, GoldGoalsInWorkspace } from './Progress/Progress';
import { SetGoldGoal } from './Setting/Setting';
import { panelPadding } from '../../Design/responsive';
import { stackedFormSx } from '../../Design/responsive';

const statusLabels: Record<GoldGoalStatus, string> = {
    [GoldGoalStatus.unknown]: 'Gold not observed',
    [GoldGoalStatus.reached]: 'Reached',
    [GoldGoalStatus.overdue]: 'Deadline passed',
    [GoldGoalStatus.noPace]: 'No rising pace recorded',
    [GoldGoalStatus.onTrack]: 'On track at recorded pace',
    [GoldGoalStatus.behind]: 'Behind at recorded pace',
    [GoldGoalStatus.projected]: 'Projected from recorded pace',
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
    const rate = farmEstimate
        ? `${formatRate(farmEstimate.medianRealizedCopperPerHour)} median realized across ${farmEstimate.sessionCount} ended session${farmEstimate.sessionCount === 1 ? '' : 's'}`
        : 'unknown (no measured sessions in scope)';
    const hours = farmEstimate?.activeHoursToTarget;
    return (
        <Typography variant='body2'>
            Measured farm pace (alternative, not added to ledger pace): {rate} in the last {paceWindowDays} days
            {hours != null && ` · about ${hours.toLocaleString()} active farming hours to target at that rate`}
        </Typography>
    );
};

const GoalRow = ({ goal, characters, busy, onEdit, onClose }: { goal: GoldGoalProgress; characters: CharacterNames; busy: boolean; onEdit: () => void; onClose: () => void }) => {
    const observed = goal.observedCopper;
    const percent = observed === undefined || observed === null ? undefined : Math.min(100, Math.floor((observed / goal.targetCopper) * 100));
    const scope = goal.characterId ? characters.nameOf(goal.characterId) : 'All characters';
    return (
        <Paper variant='outlined' component='li' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.75, listStyle: 'none' }}>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                <Typography variant='h6' component='h3'>{goal.name}</Typography>
                <Chip size='small' color={statusColors[goal.status]} label={statusLabels[goal.status]} />
                <Typography color='text.secondary'>{scope}</Typography>
            </Box>
            <Typography>
                {formatOptionalCopper(observed)} observed of {formatSignedCopper(goal.targetCopper)}
                {percent !== undefined && ` (${percent}%)`}
                {goal.remainingCopper !== undefined && goal.remainingCopper !== null && goal.remainingCopper > 0 && ` · ${formatSignedCopper(goal.remainingCopper)} to go`}
            </Typography>
            {percent !== undefined && <LinearProgress variant='determinate' value={percent} aria-label={`${goal.name}: ${percent}% of target observed`} />}
            {goal.characterMissing && <Typography variant='caption' color='text.secondary'>This character is no longer in the workspace, so its gold is unknown.</Typography>}
            {goal.unobservedCharacters > 0 && !goal.characterMissing && (
                <Typography variant='caption' color='text.secondary'>
                    {goal.unobservedCharacters} character{goal.unobservedCharacters === 1 ? ' has' : 's have'} no observed gold and add{goal.unobservedCharacters === 1 ? 's' : ''} nothing; the observed sum is a lower bound.
                </Typography>
            )}
            {goal.oldestGoldObservedAt && <Typography variant='caption' color='text.secondary'>Oldest gold observation in scope: {formatRelative(goal.oldestGoldObservedAt)}. Import again to refresh.</Typography>}
            <Typography variant='body2'>
                Recorded pace: {goal.paceCopperPerDay === undefined || goal.paceCopperPerDay === null
                    ? `unknown (no counted ledger cash flow in the last ${goal.paceWindowDays} days)`
                    : `${formatSignedCopper(goal.paceCopperPerDay, true)}/day from ${goal.paceCashFlows} ledger cash flow${goal.paceCashFlows === 1 ? '' : 's'} in the last ${goal.paceWindowDays} days`}
                {goal.projectedAt && ` · reached around ${formatInstant(goal.projectedAt)} if that pace holds`}
            </Typography>
            <MeasuredFarmPace farmEstimate={goal.farmEstimate} paceWindowDays={goal.paceWindowDays} />
            {goal.deadline && (
                <Typography variant='body2'>
                    Deadline {formatInstant(goal.deadline)}
                    {goal.requiredCopperPerDay !== undefined && goal.requiredCopperPerDay !== null && ` · needs ${formatSignedCopper(goal.requiredCopperPerDay)}/day`}
                    {goal.requiredCopperPerHour !== undefined && goal.requiredCopperPerHour !== null && ` (${formatRate(goal.requiredCopperPerHour)} at ${goal.dailyMinutes} min of play a day)`}
                </Typography>
            )}
            <Box sx={{ display: 'flex', gap: 1 }}>
                <Button size='small' disabled={busy} onClick={onEdit} aria-label={`Edit gold goal ${goal.name}`}>Edit</Button>
                <Button size='small' disabled={busy} onClick={onClose} aria-label={`Stop tracking gold goal ${goal.name}`}>Stop tracking</Button>
            </Box>
        </Paper>
    );
};

/**
 * Gold goals of a workspace: a target the player sets, measured against gold observed by imports and paced by the
 * realized ledger. All sums, rates and dates come from the server.
 */
export const GoldGoalsPanel = ({ workspaceId, characters }: { workspaceId: string; characters: CharacterNames }) => {
    const [result] = GoldGoalsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [setGoal] = SetGoldGoal.use();
    const [closeGoal] = CloseGoldGoal.use();
    const runner = useCommandRunner();
    const [draft, setDraft] = useState<Draft>(emptyDraft);
    const overview = result.data?.[0];
    const goals = overview?.goals ?? [];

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
        }, 'The gold goal could not be saved.');
        if (done) setDraft(emptyDraft);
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

    const close = (goal: GoldGoalProgress) => runner.run(() => {
        closeGoal.workspaceId = Guid.parse(workspaceId);
        closeGoal.goalId = goal.goalId;
        return closeGoal.execute();
    }, 'The gold goal could not be closed.');

    return (
        <Paper variant='outlined' component='section' aria-labelledby='gold-goals-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography id='gold-goals-title' variant='h2' component='h2'>Gold goals</Typography>
            <Typography color='text.secondary'>
                Progress compares your target with the gold last observed by an import. Pace is the realized ledger net over the window you choose, so it only knows the cash flows recorded here. A projected date is arithmetic on that history, not a forecast.
            </Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData && !!overview} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                {overview && (
                    <>
                        <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
                            {overview.containsDemoData && <Chip size='small' variant='outlined' label='Demo data' />}
                            <Typography>
                                Observed gold across {overview.charactersInWorkspace} character{overview.charactersInWorkspace === 1 ? '' : 's'}: {formatOptionalCopper(overview.observedAccountCopper)}
                                {overview.unobservedCharacters > 0 && ` (${overview.unobservedCharacters} without an observation)`}
                            </Typography>
                        </Box>
                        {goals.length === 0
                            ? <Typography color='text.secondary'>No gold goals yet.</Typography>
                            : (
                                <Box component='ul' sx={{ m: 0, p: 0, display: 'flex', flexDirection: 'column', gap: 1 }}>
                                    {goals.map(goal => <GoalRow key={goal.goalId.toString()} goal={goal} characters={characters} busy={runner.busy} onEdit={() => edit(goal)} onClose={() => close(goal)} />)}
                                </Box>
                            )}
                    </>
                )}
            </QueryState>
            <Typography variant='h6' component='h3'>{draft.goalId ? 'Edit gold goal' : 'Set a gold goal'}</Typography>
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'flex-start', ...stackedFormSx }}>
                <TextField size='small' label='Goal name' value={draft.name} onChange={e => change({ name: e.target.value })} sx={{ minWidth: 200 }} slotProps={{ htmlInput: { maxLength: 80 } }} />
                <TextField size='small' label='Target (gold)' value={draft.target} onChange={e => change({ target: e.target.value })} error={!!draft.target && (targetCopper === undefined || targetCopper <= 0)} helperText='For example 1000 or 12.5' sx={{ width: 170 }} />
                <TextField select size='small' label='Counts gold of' value={draft.characterId} onChange={e => change({ characterId: e.target.value })} sx={{ minWidth: 180 }}>
                    <MenuItem value=''>All characters</MenuItem>
                    {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                </TextField>
                <TextField size='small' type='date' label='Deadline (optional)' value={draft.deadline} onChange={e => change({ deadline: e.target.value })} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField size='small' type='number' label='Pace window (days)' value={draft.paceWindowDays} onChange={e => change({ paceWindowDays: e.target.value })} helperText='1 to 90' slotProps={{ htmlInput: { min: 1, max: 90 } }} sx={{ width: 170 }} />
                <TextField size='small' type='number' label='Play time a day (min, optional)' value={draft.dailyMinutes} onChange={e => change({ dailyMinutes: e.target.value })} helperText='Used for the needed gold per hour' slotProps={{ htmlInput: { min: 1, max: 1440 } }} sx={{ width: 230 }} />
                <Button variant='contained' disabled={runner.busy || !valid} onClick={save}>{draft.goalId ? 'Save changes' : 'Set gold goal'}</Button>
                {draft.goalId && <Button disabled={runner.busy} onClick={() => setDraft(emptyDraft)}>Cancel</Button>}
            </Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Paper>
    );
};
