// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { Box, Button, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ReputationForCharacter } from './Progress/Progress';
import { SetReputationGoal } from './GoalSetting/GoalSetting';
import { CloseReputationGoal } from './GoalClosing/GoalClosing';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { CatalogNotice, DemoChip, Panel, RunError, evidenceLabels, label, standings, useRun } from '../progressionShared';

const goalTargets = [5, 6, 7, 8];
const standingRank = (id?: number | null) => id != null && id >= 1 && id <= 8 ? id : 0;

type ReputationProgress = NonNullable<ReturnType<typeof ReputationForCharacter.use>[0]['data']>;

const ObservedStandings = ({ rows }: { rows: ReputationProgress['standings'] }) => {
    const observed = (rows ?? [])
        .filter(row => row.isHeader !== true)
        .sort((a, b) => standingRank(b.standingId) - standingRank(a.standingId) || (a.name ?? '').localeCompare(b.name ?? ''));
    if (observed.length === 0) return null;

    return (
        <Panel title='Client-observed standings'>
            <Typography variant='body2' color='text.secondary'>Only non-header factions visible in the last client observation are shown.</Typography>
            <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
                {observed.map((row, index) => (
                    <li key={index}>
                        <Typography variant='body2' component='span'>
                            {row.name ?? (row.factionId != null ? `Faction ${row.factionId}` : 'Unnamed faction')} · {label(standings, standingRank(row.standingId))}
                        </Typography>
                    </li>
                ))}
            </Box>
        </Panel>
    );
};

/** Standing, goals and repeatable sources per faction for one character. */
export const ReputationTab = ({ characterId }: { characterId: Guid }) => {
    const [result, perform] = ReputationForCharacter.use({ characterId });
    const refresh = useCallback(() => { perform({ characterId }); }, [perform, characterId]);
    const [setGoal] = SetReputationGoal.use();
    const [closeGoal] = CloseReputationGoal.use();
    const { run, error, busy } = useRun(refresh);
    const [targets, setTargets] = useState<Record<string, number>>({});
    const data = result.data;

    const set = (faction: unknown, target: number) => {
        setGoal.characterId = characterId as never;
        setGoal.faction = faction as never;
        setGoal.target = target as never;
        run(setGoal);
    };
    const close = (faction: unknown) => {
        closeGoal.characterId = characterId as never;
        closeGoal.faction = faction as never;
        run(closeGoal);
    };

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage='Character not found.'>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <ObservedStandings rows={data.standings} />
                    <CatalogNotice catalog={data.catalog} />
                    <Panel title='Reputation' action={
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                            <DemoChip isDemo={data.isDemo} />
                            <Typography variant='body2' color='text.secondary'>Observed {data.observedAt ? formatRelative(data.observedAt) : 'never'}</Typography>
                            <CompletenessChip completeness={data.completeness} />
                        </Box>
                    }>
                        <RunError error={error} />
                        {data.factions.map(faction => {
                            const key = String(faction.faction);
                            const target = targets[key] ?? 6;
                            return (
                                <Paper key={key} variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                        <Typography variant='subtitle1' component='h3'>{faction.name}</Typography>
                                        <Chip size='small' variant={faction.observed ? 'filled' : 'outlined'} label={faction.observed ? label(standings, faction.standing) : 'Standing not observed'} />
                                        {faction.observed && faction.value != null && <Typography variant='body2'>{faction.value}{faction.max != null ? ` / ${faction.max}` : ''}</Typography>}
                                        {faction.goalTarget != null && <Chip size='small' color={faction.goalReached ? 'success' : 'info'} label={`Goal: ${label(standings, faction.goalTarget)}${faction.goalReached ? ' (reached)' : ''}`} />}
                                    </Box>
                                    {faction.goalTarget != null && !faction.goalReached && (
                                        <Typography variant='body2'>
                                            {faction.remainingToGoal != null ? `${faction.remainingToGoal} reputation to go (estimate from catalog spans)` : faction.remainingUnknownReason ?? 'Remaining reputation unknown.'}
                                        </Typography>
                                    )}
                                    {faction.sources.map(source => (
                                        <Typography key={source.key} variant='body2' color='text.secondary'>
                                            {source.description} · {label(evidenceLabels, source.evidence)} · {source.repeatable ? 'repeatable' : 'once'}
                                            {source.reputationPerCompletion != null ? ` · ${source.reputationPerCompletion} per completion` : ' · amount unknown'}
                                            {source.completionsNeeded != null ? ` · about ${source.completionsNeeded} completions` : ''}
                                            {source.minutesNeeded != null ? ` · about ${source.minutesNeeded} min (estimate)` : ''}
                                            {source.usable === false ? ' · no longer usable at this standing' : ''}
                                            {source.note ? ` — ${source.note}` : ''}
                                        </Typography>
                                    ))}
                                    {faction.sources.length === 0 && <Typography variant='body2' color='text.secondary'>No reputation source is known for this faction.</Typography>}
                                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                        <TextField select size='small' label='Target' value={target} onChange={e => setTargets(previous => ({ ...previous, [key]: Number(e.target.value) }))} sx={{ minWidth: 130 }}>
                                            {goalTargets.map(value => <MenuItem key={value} value={value}>{standings[value]}</MenuItem>)}
                                        </TextField>
                                        <Button size='small' disabled={busy} onClick={() => set(faction.faction, target)}>{faction.goalTarget != null ? 'Change goal' : 'Set goal'}</Button>
                                        {faction.goalTarget != null && <Button size='small' disabled={busy} onClick={() => close(faction.faction)}>Close goal</Button>}
                                    </Box>
                                </Paper>
                            );
                        })}
                    </Panel>
                </Box>
            )}
        </QueryState>
    );
};
