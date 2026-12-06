// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { Box, Button, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { ReputationForCharacter } from './Progress/Progress';
import { SetReputationGoal } from './GoalSetting/GoalSetting';
import { CloseReputationGoal } from './GoalClosing/GoalClosing';
import { ReputationSessionsPanel } from './SessionRates/ReputationSessionsPanel';
import { useBuildMarkers } from '../../Accounts/Import/BuildMarkers/useBuildMarkers';
import { ReputationSessionRatesForCharacter } from './SessionRates/SessionRates';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { fillTemplate } from '../../Localization/fillTemplate';
import { CatalogNotice, DemoChip, Panel, RunError, label, useProgressionLabels, useRun } from '../progressionShared';
import { progressionText } from '../progressionText';
import { reputationText } from './reputationText';
import { TurnInsForCharacter } from './TurnIns/Planning/Planning';
import { TurnInCard } from './TurnIns/TurnInCard';
import { turnInText } from './TurnIns/turnInText';

const goalTargets = [5, 6, 7, 8];
const standingRank = (id?: number | null) => id != null && id >= 1 && id <= 8 ? id : 0;

type ReputationProgress = NonNullable<ReturnType<typeof ReputationForCharacter.use>[0]['data']>;

const ObservedStandings = ({ rows }: { rows: ReputationProgress['standings'] }) => {
    const { observed: text } = useTranslation(reputationText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const observed = (rows ?? [])
        .filter(row => row.isHeader !== true)
        .sort((a, b) => standingRank(b.standingId) - standingRank(a.standingId) || (a.name ?? '').localeCompare(b.name ?? ''));
    if (observed.length === 0) return null;

    return (
        <Panel title={text.title}>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            <Box component='ul' sx={{ m: 0, pl: 2.5 }}>
                {observed.map((row, index) => (
                    <li key={index}>
                        <Typography variant='body2' component='span'>
                            {fillTemplate(text.line, { name: row.name ?? (row.factionId != null ? fillTemplate(text.faction, { id: row.factionId }) : text.unnamed), standing: label(labels.standings, standingRank(row.standingId), shared.unknown) })}
                        </Typography>
                    </li>
                ))}
            </Box>
        </Panel>
    );
};

/** Standing, goals and repeatable sources per faction for one character. */
export const ReputationTab = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const { tab: text } = useTranslation(reputationText);
    const turnIn = useTranslation(turnInText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const [result, perform] = ReputationForCharacter.use({ characterId });
    const [sessionRates] = ReputationSessionRatesForCharacter.use({ workspaceId, characterId });
    const [turnIns] = TurnInsForCharacter.use({ workspaceId, characterId });
    const turnInData = turnIns.data?.[0];
    const plans = turnInData?.plans ?? [];
    const sessionData = sessionRates.data?.[0];
    const markers = useBuildMarkers(sessionData?.goals.length ? workspaceId : undefined);
    const refresh = useCallback(() => { perform({ characterId }); }, [perform, characterId]);
    const [setGoal] = SetReputationGoal.use();
    const [closeGoal] = CloseReputationGoal.use();
    const { run, error, busy } = useRun(refresh);
    const [targets, setTargets] = useState<Record<string, number>>({});
    const data = result.data;

    const set = (faction: unknown, target: number) => {
        setGoal.workspaceId = workspaceId;
        setGoal.characterId = characterId as never;
        setGoal.faction = faction as never;
        setGoal.target = target as never;
        run(setGoal);
    };
    const close = (faction: unknown) => {
        closeGoal.workspaceId = workspaceId;
        closeGoal.characterId = characterId as never;
        closeGoal.faction = faction as never;
        run(closeGoal);
    };

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage={text.notFound}>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <ObservedStandings rows={data.standings} />
                    <CatalogNotice catalog={data.catalog} />
                    <Panel title={text.title} action={
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                            <DemoChip isDemo={data.isDemo} />
                            <Typography variant='body2' color='text.secondary'>{fillTemplate(text.observedAt, { when: data.observedAt ? formatRelative(data.observedAt) : text.never })}</Typography>
                            <CompletenessChip completeness={data.completeness} />
                        </Box>
                    }>
                        <RunError error={error} />
                        {data.factions.map(faction => {
                            const key = String(faction.faction);
                            const factionId = Number(key);
                            const plan = plans.find(candidate => candidate.recipe.factionId === factionId);
                            const target = targets[key] ?? 6;
                            const sessionRate = sessionData?.goals.find(rate => String(rate.faction) === key);
                            return (
                                <Paper key={key} variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                        <Typography variant='subtitle1' component='h3'>{faction.name}</Typography>
                                        <Chip size='small' variant={faction.observed ? 'filled' : 'outlined'} label={faction.observed ? label(labels.standings, faction.standing, shared.unknown) : text.notObserved} />
                                        {faction.observed && faction.value != null && <Typography variant='body2'>{faction.value}{faction.max != null ? fillTemplate(text.of, { max: faction.max }) : ''}</Typography>}
                                        {faction.goalTarget != null && <Chip size='small' color={faction.goalReached ? 'success' : 'info'} label={`${fillTemplate(text.goal, { standing: label(labels.standings, faction.goalTarget, shared.unknown) })}${faction.goalReached ? text.reached : ''}`} />}
                                    </Box>
                                    {faction.goalTarget != null && !faction.goalReached && (
                                        <Typography variant='body2'>
                                            {faction.remainingToGoal != null ? fillTemplate(text.remaining, { amount: faction.remainingToGoal }) : faction.remainingUnknownReason ?? text.remainingUnknown}
                                        </Typography>
                                    )}
                                    {!data.isDemo && faction.goalTarget != null && (
                                        <QueryState isPerforming={sessionRates.isPerforming} hasData={sessionRates.hasData}
                                            isAuthorized={sessionRates.isAuthorized} isSuccess={sessionRates.isSuccess}>
                                            {sessionRate && sessionData && (
                                                <ReputationSessionsPanel workspaceId={workspaceId} characterId={characterId} rate={sessionRate}
                                                    available={sessionData.availableSessions} reached={faction.goalReached} markers={markers} />
                                            )}
                                        </QueryState>
                                    )}
                                    {faction.sources.map(source => (
                                        <Typography key={source.key} variant='body2' color='text.secondary'>
                                            {fillTemplate(text.source, { description: source.description, evidence: label(labels.evidenceLabels, source.evidence, shared.unknown), frequency: source.repeatable ? text.repeatable : text.once })}
                                            {source.reputationPerCompletion != null ? fillTemplate(text.perCompletion, { amount: source.reputationPerCompletion }) : text.amountUnknown}
                                            {source.completionsNeeded != null ? fillTemplate(text.completions, { count: source.completionsNeeded }) : ''}
                                            {source.minutesNeeded != null ? fillTemplate(text.minutes, { minutes: source.minutesNeeded }) : ''}
                                            {source.usable === false ? text.notUsable : ''}
                                            {source.note ? fillTemplate(text.note, { note: source.note }) : ''}
                                        </Typography>
                                    ))}
                                    {faction.sources.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noSources}</Typography>}
                                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                        <TextField select size='small' label={text.target} value={target} onChange={e => setTargets(previous => ({ ...previous, [key]: Number(e.target.value) }))} sx={{ minWidth: 130, flex: { xs: '1 1 100%', sm: '0 0 auto' } }}>
                                            {goalTargets.map(value => <MenuItem key={value} value={value}>{labels.standings[value]}</MenuItem>)}
                                        </TextField>
                                        <Button size='small' sx={{ minHeight: { xs: 44, sm: 'auto' } }} disabled={busy} onClick={() => set(faction.faction, target)}>{faction.goalTarget != null ? text.changeGoal : text.setGoal}</Button>
                                        {faction.goalTarget != null && <Button size='small' sx={{ minHeight: { xs: 44, sm: 'auto' } }} disabled={busy} onClick={() => close(faction.faction)}>{text.closeGoal}</Button>}
                                    </Box>
                                    {!data.isDemo && factionId > 0 && turnIns.isSuccess && turnInData && (
                                        <TurnInCard workspaceId={workspaceId} characterId={characterId} factionId={factionId} plan={plan} />
                                    )}
                                </Paper>
                            );
                        })}
                        {!data.isDemo && plans.filter(plan => !data.factions.some(faction => Number(faction.faction) === plan.recipe.factionId)).map(plan => (
                            <Paper key={plan.recipe.factionId} variant='outlined' sx={{ p: 1.5 }}>
                                <Typography variant='subtitle1' component='h3'>{fillTemplate(turnIn.factionNumber, { id: plan.recipe.factionId })}</Typography>
                                <TurnInCard workspaceId={workspaceId} characterId={characterId} factionId={plan.recipe.factionId} plan={plan} />
                            </Paper>
                        ))}
                    </Panel>
                </Box>
            )}
        </QueryState>
    );
};
