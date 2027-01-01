// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Checkbox, NumberInput, Surface, Tabs } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { Guid } from '@cratis/fundamentals';
import { LevelingRouteForCharacter, LevelingStateForCharacter } from './Route/Route';
import { SetLevelingPreferences } from './Preferences/Preferences';
import { SkipLevelingStep } from './StepSkipping/StepSkipping';
import { DeferLevelingStep } from './StepDeferral/StepDeferral';
import { MarkQuestCompleteManually } from '../Quests/ManualCompletion/ManualCompletion';
import { QuestJournalForCharacter } from '../Quests/Journal/Journal';
import { FoldedSection } from '../../Design/FoldedSection';
import { isUnsavedDraft, type SectionSign } from '../../Design/fold';
import { useScrollToAnchor } from '../../Design/useScrollToAnchor';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { formatRelative } from '../../Design/format';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CatalogNotice, DemoChip, Notes, Panel, RunError, copperOrUnknown, label, useProgressionLabels, useRunner } from '../progressionShared';
import { CommandRunViewModel } from '../CommandRunViewModel';
import { progressionText } from '../progressionText';
import { levelingText } from './levelingText';
import { LevelSplitsPanel } from './Splits/LevelSplitsPanel';
import { levelSplitsText } from './Splits/levelSplitsText';
import './LevelingTab.css';

/** The next few steps are what the player acts on; the rest open on request. */
const firstSteps = 3;

type Route = NonNullable<ReturnType<typeof LevelingRouteForCharacter.use>[0]['data']>;

const PreferencesForm = withViewModel<CommandRunViewModel, { characterId: Guid; route: Route; onChanged: () => void; onSignChange: (sign: SectionSign) => void }>(CommandRunViewModel, ({ viewModel, props: { characterId, route, onChanged, onSignChange } }) => {
    const { preferences: text } = useTranslation(levelingText);
    const labels = useProgressionLabels();
    const [command] = SetLevelingPreferences.use();
    const { run, error, busy } = useRunner(viewModel, onChanged);
    const [style, setStyle] = useState(Number(route.preferences.style));
    const [avoidPvp, setAvoidPvp] = useState(route.preferences.avoidPvp);
    const [solo, setSolo] = useState(route.preferences.solo);
    const [horizon, setHorizon] = useState<number | null>(route.preferences.horizon);
    const styleId = useId();
    const horizonId = useId();

    const unsaved = isUnsavedDraft([style, horizon, avoidPvp, solo], [[Number(route.preferences.style), route.preferences.horizon, route.preferences.avoidPvp, route.preferences.solo]]);
    const sign = error ? 'problem' : unsaved ? 'unsaved' : undefined;
    useEffect(() => onSignChange(sign), [onSignChange, sign]);

    const submit = () => {
        command.characterId = characterId as never;
        command.style = style as never;
        command.avoidPvp = avoidPvp;
        command.solo = solo;
        command.horizon = horizon ?? route.preferences.horizon;
        run(command);
    };

    return (
        <div className='leveling-tab__stack leveling-tab__stack--tight'>
            <div className='leveling-tab__form'>
                <div className='leveling-tab__field leveling-tab__field--style'>
                    <label id={`${styleId}-label`} htmlFor={styleId}>{text.style}</label>
                    <Dropdown<number | null> id={styleId} aria-labelledby={`${styleId}-label`} placeholder='' value={style} onChange={value => setStyle(value ?? style)}
                        options={labels.levelingStyles.map((name, index) => ({ value: index, label: name }))} />
                </div>
                <div className='leveling-tab__field leveling-tab__field--horizon'>
                    <label htmlFor={horizonId}>{text.stepsShown}</label>
                    <NumberInput id={horizonId} value={horizon} onChange={setHorizon} maximumFractionDigits={20} useGrouping={false} />
                </div>
                <Checkbox checked={avoidPvp} onChange={setAvoidPvp} label={text.avoidPvp} />
                <Checkbox checked={solo} onChange={setSolo} label={text.solo} />
                <Button onClick={submit} disabled={busy}>{text.save}</Button>
            </div>
            {route.preferencesAreDefault && <span className='progression-caption'>{text.defaults}</span>}
            <RunError error={error} />
        </div>
    );
});

/** Next leveling steps of one character with the reason, prerequisites and confidence of each. */
const LevelingRoutePanel = withViewModel<CommandRunViewModel, { characterId: Guid }>(CommandRunViewModel, ({ viewModel, props: { characterId } }) => {
    useScrollToAnchor();
    const [notModeledChoice, setNotModeledChoice] = useState<boolean>();
    const [preferencesChoice, setPreferencesChoice] = useState<boolean>();
    const [preferencesSign, setPreferencesSign] = useState<SectionSign>();
    const { tab: text } = useTranslation(levelingText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const { locale, number } = useMessageFormat();
    const [result, perform] = LevelingRouteForCharacter.use({ characterId });
    const refresh = useCallback(() => { perform({ characterId }); }, [perform, characterId]);
    // A read right after a command can be older than the change, so read again when the live state has changed.
    const [state] = LevelingStateForCharacter.use({ characterId });
    const [journal] = QuestJournalForCharacter.use({ characterId });
    useRefreshOn(state.isReady && journal.isReady ? JSON.stringify([state.data, journal.data]) : undefined, refresh);
    const [skip] = SkipLevelingStep.use();
    const [defer] = DeferLevelingStep.use();
    const [complete] = MarkQuestCompleteManually.use();
    const { run, error, busy } = useRunner(viewModel, refresh);
    const data = result.isReady && result.hasData ? result.data : undefined;
    const [showsAll, setShowsAll] = useState(false);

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
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage={text.notFound}>
            {data && (
                <div className='leveling-tab__stack'>
                    <CatalogNotice catalog={data.catalog} />
                    <Notes title={text.blocking} items={data.blocking} severity='warning' />
                    <Panel title={text.nextSteps} action={
                        <div className='leveling-tab__row'>
                            <span className='progression-text progression-text--small progression-muted'>
                                {fillTemplate(text.questsObserved, { level: data.level != null ? fillTemplate(text.level, { level: data.level }) : text.levelUnknown, when: data.questsObservedAt ? formatRelative(data.questsObservedAt, undefined, locale) : text.never })}
                            </span>
                            <CompletenessChip completeness={data.questCompleteness} />
                            <DemoChip isDemo={data.isDemo} />
                        </div>
                    }>
                        <span className='progression-caption'>
                            {fillTemplate(text.coverage, { low: data.catalogLowestLevel, high: data.catalogHighestLevel })}
                        </span>
                        <RunError error={error} />
                        {data.steps.length === 0 && <p className='progression-text progression-muted'>{text.noSteps}</p>}
                        {(showsAll ? data.steps : data.steps.slice(0, firstSteps)).map((step, index) => (
                            <Surface key={step.key} as='article' className='leveling-tab__step'>
                                <div className='leveling-tab__row leveling-tab__row--wrap'>
                                    <h3 className='progression-subheading'>{index + 1}. {step.name}</h3>
                                    <Tag severity='secondary' value={step.zone} />
                                    <Tag severity='secondary' value={fillTemplate(text.stepLevel, { level: step.minLevel })} />
                                    {step.inQuestLog && <Tag severity='info' value={text.inQuestLog} />}
                                    {step.group && <Tag severity='secondary' value={text.group} />}
                                    {step.dungeon && <Tag severity='secondary' value={text.dungeon} />}
                                    {step.prerequisites.length > 0 && <Tag severity='secondary' value={text.prerequisiteTag} />}
                                    {step.alternatives.length > 0 && <Tag severity='secondary' value={text.alternativeTag} />}
                                    {step.pvpRisk && <Tag severity='warn' value={text.pvpRisk} />}
                                    <Tag severity='secondary' value={fillTemplate(text.confidence, { confidence: label(labels.confidences, step.confidence, shared.unknown).toLowerCase() })} />
                                </div>
                                <details className='leveling-tab__details'>
                                    <summary>{text.details}</summary>
                                    <div className='leveling-tab__stack leveling-tab__stack--tight'>
                                        <p className='progression-text progression-text--small'>{step.why.join(' ')}</p>
                                        <p className='progression-text progression-text--small progression-muted'>
                                            {step.minutes != null ? fillTemplate(text.minutes, { minutes: step.minutes }) : text.durationUnknown} · {step.experience != null ? fillTemplate(text.experience, { xp: step.experience }) : text.experienceUnknown} · {fillTemplate(text.reward, { reward: copperOrUnknown(step.rewardCopper, shared.unknown, locale) })}
                                            {step.experiencePerMinute != null ? fillTemplate(text.pace, { xp: number(Number(step.experiencePerMinute), 0) }) : ''}
                                        </p>
                                        <span className='progression-caption'>{step.confidenceReason} {step.completionSignal}</span>
                                        {step.prerequisites.length > 0 && (
                                            <span className='leveling-tab__caption'>{fillTemplate(text.prerequisites, { items: step.prerequisites.map(p => fillTemplate(text.prerequisite, { name: p.name, evidence: label(labels.questEvidences, p.evidence, shared.unknown).toLowerCase() })).join('; ') })}</span>
                                        )}
                                        {step.alternatives.length > 0 && (
                                            <span className='leveling-tab__caption'>{fillTemplate(text.alternatives, { items: step.alternatives.map(a => fillTemplate(text.alternative, { name: a.name, zone: a.zone })).join('; ') })}</span>
                                        )}
                                    </div>
                                </details>
                                <div className='leveling-tab__row leveling-tab__row--wrap'>
                                    <Button size='small' variant='ghost' disabled={busy} onClick={() => markComplete(step.quest)}>{text.markComplete}</Button>
                                    <Button size='small' variant='ghost' disabled={busy} onClick={() => deferStep(step.key)}>{text.defer}</Button>
                                    <Button size='small' variant='ghost' disabled={busy} onClick={() => skipStep(step.key)}>{text.skip}</Button>
                                </div>
                            </Surface>
                        ))}
                        {data.steps.length > firstSteps && <div><Button size='small' variant='outline' aria-expanded={showsAll} onClick={() => setShowsAll(!showsAll)}
                            label={fillTemplate(showsAll ? text.showFewer : text.showAll, { count: showsAll ? firstSteps : data.steps.length })} /></div>}
                        <span className='progression-caption'>
                            {fillTemplate(text.leftOut, {
                                complete: data.counts.complete, aboveLevel: data.counts.aboveLevel, locked: data.counts.lockedByPrerequisites,
                                unknown: data.counts.eligibilityUnknown, notForCharacter: data.counts.notForThisCharacter,
                                filtered: data.counts.filteredByPreferences, skipped: data.counts.skipped, deferred: data.counts.deferred,
                            })}
                        </span>
                    </Panel>
                    <FoldedSection title={text.preferencesTitle} titleId='leveling-preferences' level='h2'
                        choice={preferencesChoice} onChoose={setPreferencesChoice} sign={preferencesSign}>
                        <PreferencesForm key={`${data.preferences.style}-${data.preferences.horizon}-${data.preferences.avoidPvp}-${data.preferences.solo}`}
                            characterId={characterId} route={data} onChanged={refresh} onSignChange={setPreferencesSign} />
                    </FoldedSection>
                    {data.notModeled.length > 0 && <FoldedSection title={text.notModeled} titleId='leveling-not-modeled' level='h2'
                        choice={notModeledChoice} onChoose={setNotModeledChoice}>
                        <ul className='progression-list'>{data.notModeled.map(item => <li key={item}>{item}</li>)}</ul>
                    </FoldedSection>}
                </div>
            )}
        </QueryState>
    );
});

export const LevelingTab = ({ characterId }: { characterId: Guid }) => {
    const { tab: route } = useTranslation(levelingText);
    const splits = useTranslation(levelSplitsText);
    const { selected } = useSelectedWorkspace();
    const [tab, setTab] = useState('route');

    return (
        <Tabs aria-label={splits.tabGroup} value={tab} onChange={setTab} tabs={[
            { id: 'route', label: route.nextSteps, content: <LevelingRoutePanel characterId={characterId} /> },
            { id: 'splits', label: splits.tab, content: selected && <LevelSplitsPanel key={selected.id.toString()} workspaceId={selected.id} isDemo={selected.isDemo} /> },
        ]} />
    );
};
