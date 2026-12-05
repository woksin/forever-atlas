// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { Box, Button, Checkbox, Chip, FormControlLabel, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { LevelingRouteForCharacter } from './Route/Route';
import { SetLevelingPreferences } from './Preferences/Preferences';
import { SkipLevelingStep } from './StepSkipping/StepSkipping';
import { DeferLevelingStep } from './StepDeferral/StepDeferral';
import { MarkQuestCompleteManually } from '../Quests/ManualCompletion/ManualCompletion';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CatalogNotice, DemoChip, Notes, Panel, RunError, copperOrUnknown, label, useProgressionLabels, useRun } from '../progressionShared';
import { progressionText } from '../progressionText';
import { levelingText } from './levelingText';
import { stackedFormSx } from '../../Design/responsive';

type Route = NonNullable<ReturnType<typeof LevelingRouteForCharacter.use>[0]['data']>;

const PreferencesForm = ({ characterId, route, onChanged }: { characterId: Guid; route: Route; onChanged: () => void }) => {
    const { preferences: text } = useTranslation(levelingText);
    const labels = useProgressionLabels();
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
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx }}>
                <TextField select size='small' label={text.style} value={style} onChange={e => setStyle(Number(e.target.value))} sx={{ minWidth: 200 }}>
                    {labels.levelingStyles.map((name, index) => <MenuItem key={name} value={index}>{name}</MenuItem>)}
                </TextField>
                <TextField size='small' type='number' label={text.stepsShown} value={horizon} onChange={e => setHorizon(Number(e.target.value))} sx={{ width: 120 }} slotProps={{ htmlInput: { min: 1, max: 10 } }} />
                <FormControlLabel control={<Checkbox checked={avoidPvp} onChange={e => setAvoidPvp(e.target.checked)} />} label={text.avoidPvp} />
                <FormControlLabel control={<Checkbox checked={solo} onChange={e => setSolo(e.target.checked)} />} label={text.solo} />
                <Button variant='contained' onClick={submit} disabled={busy}>{text.save}</Button>
            </Box>
            {route.preferencesAreDefault && <Typography variant='caption' color='text.secondary'>{text.defaults}</Typography>}
            <RunError error={error} />
        </Box>
    );
};

/** Next leveling steps of one character with the reason, prerequisites and confidence of each. */
export const LevelingTab = ({ characterId }: { characterId: Guid }) => {
    const { tab: text } = useTranslation(levelingText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const { number } = useMessageFormat();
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
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage={text.notFound}>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <CatalogNotice catalog={data.catalog} />
                    <Notes title={text.blocking} items={data.blocking} severity='warning' />
                    <Panel title={text.preferencesTitle} action={<DemoChip isDemo={data.isDemo} />}>
                        <PreferencesForm key={`${data.preferences.style}-${data.preferences.horizon}-${data.preferences.avoidPvp}-${data.preferences.solo}`} characterId={characterId} route={data} onChanged={refresh} />
                    </Panel>
                    <Panel title={text.nextSteps} action={
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                            <Typography variant='body2' color='text.secondary'>
                                {fillTemplate(text.questsObserved, { level: data.level != null ? fillTemplate(text.level, { level: data.level }) : text.levelUnknown, when: data.questsObservedAt ? formatRelative(data.questsObservedAt) : text.never })}
                            </Typography>
                            <CompletenessChip completeness={data.questCompleteness} />
                        </Box>
                    }>
                        <Typography variant='caption' color='text.secondary'>
                            {fillTemplate(text.coverage, { low: data.catalogLowestLevel, high: data.catalogHighestLevel })}
                        </Typography>
                        <RunError error={error} />
                        {data.steps.length === 0 && <Typography color='text.secondary'>{text.noSteps}</Typography>}
                        {data.steps.map((step, index) => (
                            <Paper key={step.key} variant='outlined' sx={{ p: 1.5, display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                                <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                    <Typography variant='subtitle1' component='h3'>{index + 1}. {step.name}</Typography>
                                    <Chip size='small' variant='outlined' label={step.zone} />
                                    <Chip size='small' variant='outlined' label={fillTemplate(text.stepLevel, { level: step.minLevel })} />
                                    {step.inQuestLog && <Chip size='small' color='info' label={text.inQuestLog} />}
                                    {step.group && <Chip size='small' label={text.group} />}
                                    {step.dungeon && <Chip size='small' label={text.dungeon} />}
                                    {step.pvpRisk && <Chip size='small' color='warning' label={text.pvpRisk} />}
                                    <Chip size='small' variant='outlined' label={fillTemplate(text.confidence, { confidence: label(labels.confidences, step.confidence, shared.unknown).toLowerCase() })} />
                                </Box>
                                <Typography variant='body2'>{step.why.join(' ')}</Typography>
                                <Typography variant='body2' color='text.secondary'>
                                    {step.minutes != null ? fillTemplate(text.minutes, { minutes: step.minutes }) : text.durationUnknown} · {step.experience != null ? fillTemplate(text.experience, { xp: step.experience }) : text.experienceUnknown} · {fillTemplate(text.reward, { reward: copperOrUnknown(step.rewardCopper, shared.unknown) })}
                                    {step.experiencePerMinute != null ? fillTemplate(text.pace, { xp: number(Number(step.experiencePerMinute), 0) }) : ''}
                                </Typography>
                                <Typography variant='caption' color='text.secondary'>{step.confidenceReason} {step.completionSignal}</Typography>
                                {step.prerequisites.length > 0 && (
                                    <Typography variant='caption'>{fillTemplate(text.prerequisites, { items: step.prerequisites.map(p => fillTemplate(text.prerequisite, { name: p.name, evidence: label(labels.questEvidences, p.evidence, shared.unknown).toLowerCase() })).join('; ') })}</Typography>
                                )}
                                {step.alternatives.length > 0 && (
                                    <Typography variant='caption'>{fillTemplate(text.alternatives, { items: step.alternatives.map(a => fillTemplate(text.alternative, { name: a.name, zone: a.zone })).join('; ') })}</Typography>
                                )}
                                <Box sx={{ display: 'flex', gap: 0.5, flexWrap: 'wrap' }}>
                                    <Button size='small' disabled={busy} onClick={() => markComplete(step.quest)}>{text.markComplete}</Button>
                                    <Button size='small' disabled={busy} onClick={() => deferStep(step.key)}>{text.defer}</Button>
                                    <Button size='small' disabled={busy} onClick={() => skipStep(step.key)}>{text.skip}</Button>
                                </Box>
                            </Paper>
                        ))}
                        <Typography variant='caption' color='text.secondary'>
                            {fillTemplate(text.leftOut, {
                                complete: data.counts.complete, aboveLevel: data.counts.aboveLevel, locked: data.counts.lockedByPrerequisites,
                                unknown: data.counts.eligibilityUnknown, notForCharacter: data.counts.notForThisCharacter,
                                filtered: data.counts.filteredByPreferences, skipped: data.counts.skipped, deferred: data.counts.deferred,
                            })}
                        </Typography>
                    </Panel>
                    <Notes title={text.notModeled} items={data.notModeled} />
                </Box>
            )}
        </QueryState>
    );
};
