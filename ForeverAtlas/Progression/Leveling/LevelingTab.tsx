// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { Box, Button, Checkbox, Chip, FormControlLabel, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { LevelingRouteForCharacter } from './Route/Route';
import { SetLevelingPreferences } from './Preferences/Preferences';
import { SkipLevelingStep } from './StepSkipping/StepSkipping';
import { DeferLevelingStep } from './StepDeferral/StepDeferral';
import { MarkQuestCompleteManually } from '../Quests/ManualCompletion/ManualCompletion';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { CatalogNotice, DemoChip, Notes, Panel, RunError, confidences, copperOrUnknown, label, levelingStyles, questEvidences, useRun } from '../progressionShared';

type Route = NonNullable<ReturnType<typeof LevelingRouteForCharacter.use>[0]['data']>;

const PreferencesForm = ({ characterId, route, onChanged }: { characterId: Guid; route: Route; onChanged: () => void }) => {
    const [command] = SetLevelingPreferences.use();
    const { run, error, busy } = useRun(onChanged);
    const [style, setStyle] = useState(Number(route.preferences.style));
    const [avoidPvp, setAvoidPvp] = useState(route.preferences.avoidPvp);
    const [solo, setSolo] = useState(route.preferences.solo);
    const [horizon, setHorizon] = useState(route.preferences.horizon);

    const submit = () => {
        command.characterId = characterId as never;
        command.style = style as never;
        command.avoidPvp = avoidPvp;
        command.solo = solo;
        command.horizon = horizon;
        run(command);
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                <TextField select size='small' label='Style' value={style} onChange={e => setStyle(Number(e.target.value))} sx={{ minWidth: 200 }}>
                    {levelingStyles.map((name, index) => <MenuItem key={name} value={index}>{name}</MenuItem>)}
                </TextField>
                <TextField size='small' type='number' label='Steps shown' value={horizon} onChange={e => setHorizon(Number(e.target.value))} sx={{ width: 120 }} slotProps={{ htmlInput: { min: 1, max: 10 } }} />
                <FormControlLabel control={<Checkbox checked={avoidPvp} onChange={e => setAvoidPvp(e.target.checked)} />} label='Avoid PvP risk' />
                <FormControlLabel control={<Checkbox checked={solo} onChange={e => setSolo(e.target.checked)} />} label='Solo only' />
                <Button variant='contained' onClick={submit} disabled={busy}>Save preferences</Button>
            </Box>
            {route.preferencesAreDefault && <Typography variant='caption' color='text.secondary'>These are the defaults; nothing has been saved for this character.</Typography>}
            <RunError error={error} />
        </Box>
    );
};

/** Next leveling steps of one character with the reason, prerequisites and confidence of each. */
export const LevelingTab = ({ characterId }: { characterId: Guid }) => {
    const [result, perform] = LevelingRouteForCharacter.use({ characterId });
    const refresh = useCallback(() => { perform({ characterId }); }, [perform, characterId]);
    const [skip] = SkipLevelingStep.use();
    const [defer] = DeferLevelingStep.use();
    const [complete] = MarkQuestCompleteManually.use();
    const { run, error, busy } = useRun(refresh);
    const data = result.data;

    const markComplete = (quest: unknown) => {
        complete.characterId = characterId as never;
        complete.quest = quest as never;
        run(complete);
    };
    const deferStep = (stepKey: string) => {
        defer.characterId = characterId as never;
        defer.stepKey = stepKey;
        defer.hours = 24;
        run(defer);
    };
    const skipStep = (stepKey: string) => {
        skip.characterId = characterId as never;
        skip.stepKey = stepKey;
        run(skip);
    };

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage='Character not found.'>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <CatalogNotice catalog={data.catalog} />
                    <Notes title='Unknown or blocking' items={data.blocking} severity='warning' />
                    <Panel title='Preferences' action={<DemoChip isDemo={data.isDemo} />}>
                        <PreferencesForm key={`${data.preferences.style}-${data.preferences.horizon}-${data.preferences.avoidPvp}-${data.preferences.solo}`} characterId={characterId} route={data} onChanged={refresh} />
                    </Panel>
                    <Panel title='Next steps' action={
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                            <Typography variant='body2' color='text.secondary'>
                                {data.level != null ? `Level ${data.level}` : 'Level unknown'} · quests observed {data.questsObservedAt ? formatRelative(data.questsObservedAt) : 'never'}
                            </Typography>
                            <CompletenessChip completeness={data.questCompleteness} />
                        </Box>
                    }>
                        <Typography variant='caption' color='text.secondary'>
                            The catalog covers quest levels {data.catalogLowestLevel}–{data.catalogHighestLevel}. Steps are computed here from the quest graph; no guide route is used.
                        </Typography>
                        <RunError error={error} />
                        {data.steps.length === 0 && <Typography color='text.secondary'>No eligible step in the catalog for this character right now.</Typography>}
                        {data.steps.map((step, index) => (
                            <Paper key={step.key} variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                    <Typography variant='subtitle1' component='h3'>{index + 1}. {step.name}</Typography>
                                    <Chip size='small' variant='outlined' label={step.zone} />
                                    <Chip size='small' variant='outlined' label={`Level ${step.minLevel}+`} />
                                    {step.inQuestLog && <Chip size='small' color='info' label='In quest log' />}
                                    {step.group && <Chip size='small' label='Group' />}
                                    {step.dungeon && <Chip size='small' label='Dungeon' />}
                                    {step.pvpRisk && <Chip size='small' color='warning' label='PvP risk' />}
                                    <Chip size='small' variant='outlined' label={`Confidence: ${label(confidences, step.confidence).toLowerCase()}`} />
                                </Box>
                                <Typography variant='body2'>{step.why.join(' ')}</Typography>
                                <Typography variant='body2' color='text.secondary'>
                                    {step.minutes != null ? `${step.minutes} min (estimate)` : 'Duration unknown'} · {step.experience != null ? `${step.experience} XP` : 'XP unknown'} · Reward: {copperOrUnknown(step.rewardCopper)}
                                    {step.experiencePerMinute != null ? ` · ${Number(step.experiencePerMinute).toFixed(0)} XP/min (estimate)` : ''}
                                </Typography>
                                <Typography variant='caption' color='text.secondary'>{step.confidenceReason} {step.completionSignal}</Typography>
                                {step.prerequisites.length > 0 && (
                                    <Typography variant='caption'>Prerequisites: {step.prerequisites.map(p => `${p.name} (${label(questEvidences, p.evidence).toLowerCase()})`).join('; ')}</Typography>
                                )}
                                {step.alternatives.length > 0 && (
                                    <Typography variant='caption'>Alternatives: {step.alternatives.map(a => `${a.name} (${a.zone})`).join('; ')}</Typography>
                                )}
                                <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                                    <Button size='small' disabled={busy} onClick={() => markComplete(step.quest)}>Mark complete (manual)</Button>
                                    <Button size='small' disabled={busy} onClick={() => deferStep(step.key)}>Defer a day</Button>
                                    <Button size='small' disabled={busy} onClick={() => skipStep(step.key)}>Skip</Button>
                                </Box>
                            </Paper>
                        ))}
                        <Typography variant='caption' color='text.secondary'>
                            Left out: {data.counts.complete} complete, {data.counts.aboveLevel} above level, {data.counts.lockedByPrerequisites} locked by prerequisites,
                            {' '}{data.counts.eligibilityUnknown} with unknown eligibility, {data.counts.notForThisCharacter} not for this character,
                            {' '}{data.counts.filteredByPreferences} filtered by preferences, {data.counts.skipped} skipped, {data.counts.deferred} deferred.
                        </Typography>
                    </Panel>
                    <Notes title='Not modeled' items={data.notModeled} />
                </Box>
            )}
        </QueryState>
    );
};
