// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { Box, Button, Checkbox, FormControlLabel, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { SetPlanningPreferences } from './Setting';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { Panel } from '../../../Design/Planning';

export interface GoalValues {
    objective: string;
    availableMinutes: number;
    reserveCopper: number;
    maxRisk: number;
    avoidedKinds: string[];
    preferredKinds: string[];
    goldWeight: number;
    progressWeight: number;
    riskWeight: number;
    preferenceWeight: number;
    demoteContentAffected: boolean;
}

export interface GoalsPanelProps {
    workspaceId: Guid;
    /** The goals the shown advice was computed with. */
    applied: GoalValues;
    isSaved: boolean;
    objectives: string[];
    kinds: string[];
    objectiveLabels: Record<string, string>;
    kindLabels: Record<string, string>;
    /** Called after the goals were saved, so the advice is computed again with them. */
    onSaved: () => void;
}

const riskLimits = [
    { value: 0.05, label: 'Low risk only' },
    { value: 0.2, label: 'Up to moderate risk' },
    { value: 1, label: 'Any risk' },
];

const weightFields: { key: 'goldWeight' | 'progressWeight' | 'riskWeight' | 'preferenceWeight'; label: string }[] = [
    { key: 'goldWeight', label: 'Gold per hour' },
    { key: 'progressWeight', label: 'Progress per hour' },
    { key: 'riskWeight', label: 'Risk penalty' },
    { key: 'preferenceWeight', label: 'Preferred kinds' },
];

/** Goals and constraints of the advisor: objective, time, reserve, risk limit and playstyle filters. */
export const GoalsPanel = ({ workspaceId, applied, isSaved, objectives, kinds, objectiveLabels, kindLabels, onSaved }: GoalsPanelProps) => {
    const [command] = SetPlanningPreferences.use();
    const [values, setValues] = useState<GoalValues>(applied);
    const [reserveGold, setReserveGold] = useState(String(applied.reserveCopper / 10000));
    const runner = useCommandRunner('The goals could not be saved.');
    const signature = JSON.stringify(applied);

    // Saved goals arrive with the advice; the form follows them unless the player is editing.
    useEffect(() => {
        setValues(applied);
        setReserveGold(String(applied.reserveCopper / 10000));
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [signature]);

    const set = (change: Partial<GoalValues>) => setValues(current => ({ ...current, ...change }));
    const toggle = (list: 'avoidedKinds' | 'preferredKinds', kind: string) => {
        const other = list === 'avoidedKinds' ? 'preferredKinds' : 'avoidedKinds';
        setValues(current => ({
            ...current,
            [list]: current[list].includes(kind) ? current[list].filter(entry => entry !== kind) : [...current[list], kind],
            [other]: current[other].filter(entry => entry !== kind),
        }));
    };
    const reserve = Number(reserveGold);
    const isValid = Number.isFinite(reserve) && reserve >= 0 && values.availableMinutes >= 5 && values.availableMinutes <= 480;

    const save = () => runner.run(() => {
        command.workspaceId = workspaceId;
        command.objective = values.objective;
        command.availableMinutes = values.availableMinutes;
        command.reserveCopper = Math.round(reserve * 10000);
        command.maxRisk = values.maxRisk;
        command.avoidedKinds = values.avoidedKinds;
        command.preferredKinds = values.preferredKinds;
        command.goldWeight = values.goldWeight;
        command.progressWeight = values.progressWeight;
        command.riskWeight = values.riskWeight;
        command.preferenceWeight = values.preferenceWeight;
        command.demoteContentAffected = values.demoteContentAffected;
        return command.execute();
    }).then(ok => { if (ok) onSaved(); });

    return (
        <Panel title='Goals and constraints' aside={<Typography variant='caption' color='text.secondary'>{isSaved ? 'Saved for this workspace' : 'Defaults: nothing saved yet'}</Typography>}>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                <TextField select size='small' label='Objective' value={values.objective} onChange={event => set({ objective: event.target.value })} sx={{ minWidth: 180 }}>
                    {objectives.map(objective => <MenuItem key={objective} value={objective}>{objectiveLabels[objective] ?? objective}</MenuItem>)}
                </TextField>
                <TextField
                    size='small' type='number' label='Time available (minutes)' value={values.availableMinutes}
                    onChange={event => set({ availableMinutes: Number(event.target.value) })}
                    error={values.availableMinutes < 5 || values.availableMinutes > 480} helperText='5 to 480' sx={{ width: 190 }}
                />
                <TextField
                    size='small' label='Gold to keep in reserve' value={reserveGold} onChange={event => setReserveGold(event.target.value)}
                    error={!(Number.isFinite(reserve) && reserve >= 0)} helperText='Purchases never go below this' sx={{ width: 210 }}
                />
                <TextField select size='small' label='Risk limit' value={values.maxRisk} onChange={event => set({ maxRisk: Number(event.target.value) })} sx={{ minWidth: 200 }}>
                    {riskLimits.map(limit => <MenuItem key={limit.value} value={limit.value}>{limit.label}</MenuItem>)}
                </TextField>
            </Box>
            {values.objective === 'custom' && (
                <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', mt: 1.5 }}>
                    {weightFields.map(field => (
                        <TextField
                            key={field.key} size='small' type='number' label={`Weight: ${field.label}`} value={values[field.key]}
                            onChange={event => set({ [field.key]: Number(event.target.value) })} slotProps={{ htmlInput: { min: 0, max: 10, step: 0.1 } }} sx={{ width: 200 }}
                        />
                    ))}
                </Box>
            )}
            <Typography variant='subtitle2' sx={{ mt: 2 }}>Playstyle</Typography>
            <Typography variant='caption' color='text.secondary'>Excluded kinds are never suggested. Preferred kinds get the preference weight added to their score.</Typography>
            <Box component='table' sx={{ mt: 0.5, borderCollapse: 'collapse' }} aria-label='Playstyle filters'>
                <tbody>
                    {kinds.map(kind => (
                        <tr key={kind}>
                            <Box component='th' scope='row' sx={{ textAlign: 'left', fontWeight: 400, pr: 2 }}><Typography variant='body2'>{kindLabels[kind] ?? kind}</Typography></Box>
                            <td><FormControlLabel control={<Checkbox size='small' checked={values.preferredKinds.includes(kind)} onChange={() => toggle('preferredKinds', kind)} />} label='Prefer' /></td>
                            <td><FormControlLabel control={<Checkbox size='small' checked={values.avoidedKinds.includes(kind)} onChange={() => toggle('avoidedKinds', kind)} />} label='Exclude' /></td>
                        </tr>
                    ))}
                </tbody>
            </Box>
            <Typography variant='subtitle2' sx={{ mt: 2 }}>Content changes</Typography>
            <FormControlLabel
                control={<Checkbox size='small' checked={values.demoteContentAffected} onChange={event => set({ demoteContentAffected: event.target.checked })} />}
                label='Move actions affected by verified content changes below unaffected ones'
            />
            <Typography variant='caption' color='text.secondary' component='div'>
                Off by default: affected actions are only flagged. When on, they move below unaffected actions of the same tier; scores do not change.
            </Typography>
            <Box sx={{ display: 'flex', gap: 1.5, alignItems: 'center', mt: 1.5 }}>
                <Button variant='contained' size='small' disabled={runner.busy || !isValid} onClick={save}>Save goals and recompute</Button>
                {runner.succeeded && <Typography variant='caption' color='text.secondary'>Saved.</Typography>}
                {runner.errors.map(error => <Typography key={error} variant='caption' color='error'>{error}</Typography>)}
            </Box>
        </Panel>
    );
};
