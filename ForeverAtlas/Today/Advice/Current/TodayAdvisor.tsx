// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useInstanceCapText } from '../../../Agenda/Instances';
import { useNow } from '../../../Agenda/useNow';
import { LoginChecklist } from '../../../Characters/LoginChecklist/LoginChecklist';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { ActivityYieldPanel } from '../../ActivityYield/ActivityYieldPanel';
import { LoginRoute } from '../../LoginRoute/LoginRoute';
import { ReactNode, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { GenerateSessionPlan, PlansInMarket } from '../../Sessions/Generate/Generate';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { AtlasLink, AtlasLinkButton } from '../../../Design/AtlasLink';
import { Button, Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { Guid } from '@cratis/fundamentals';
import { AdviceForWorkspace } from './Current';
import { Activity, Advice, Hidden } from './adviceTypes';
import { TodayAdvisorViewModel } from './TodayAdvisorViewModel';
import { ActivityTable, EvidenceDrawer, HeadlineEmpty, HeroAction, RowEntityCards, SessionPlanPanel } from './ActivityViews';
import { useActivityText, useActivityTitles } from './useActivityText';
import { useAdviceNote } from '../useAdviceNote';
import { calmText } from '../../Calm/calmText';
import { selectCalmToday, type CalmSelection } from '../../Calm/calmToday';
import { useCalmPreference } from '../../Calm/calmTodayPreferences';
import { useMailCollectionText } from './useMailCollectionText';
import { keptChoice } from '../../../Design/keptChoice';
import { chooseHeadline, headlineAlternatives, headlineBasis } from './headline';
import { RestoreButton } from '../../Actions/ActivityActions';
import { ActivityStatesInWorkspace } from '../../Actions/Listing/Listing';
import { GoalsPanel } from '../../Preferences/Setting/GoalsPanel';
import { AdviceDownload } from '../../Export/Advice/AdviceDownload';
import { RecommendationDownload } from '../../Export/Recommendations/RecommendationDownload';
import { PreferencesForWorkspace } from '../../Preferences/Setting/Setting';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { AllSourceHealth } from '../../../Market/Sources/Health/Health';
import { useSelectedMarket } from '../../../Market/useSelectedMarket';
import { MarketSelector } from '../../../Market/MarketSelector';
import { DemoChip, FoldedPanel, Metric, Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { FoldedSection } from '../../../Design/FoldedSection';
import { stepsFromProgress } from '../../../Design/ProgressSteps';
import { useDebounced } from '../../../Design/useDebounced';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../todayText';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import './TodayAdvisor.css';

const time = (value: Date | string | undefined) => value ? new Date(value).getTime() : 0;

interface TopStripProps {
    advice: Advice;
    onRegenerate: () => void;
    busy: boolean;
    basisChoice: boolean | undefined;
    onChooseBasis: (open: boolean) => void;
}

// Warnings stay outside the closed section; the ordinary facts the plan rests on are inside it.
const TopStrip = ({ advice, onRegenerate, busy, basisChoice, onChooseBasis }: TopStripProps) => {
    const { strip: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const strip = advice.strip;
    const relative = (value: Date | string | undefined) => formatRelative(value, undefined, format.locale);
    const marketData = strip.hasMarketData
        ? <Tag severity={strip.marketIsStale ? 'warn' : 'secondary'} value={format.fill(strip.marketIsStale ? text.marketDataStale : text.marketData, { time: relative(strip.marketDataAt) })} />
        : <Tag severity='warn' value={text.noMarketData} />;
    const marketDataWarns = !strip.hasMarketData || strip.marketIsStale;
    const reset = strip.nextResetAt && (
        <Tag severity='secondary'
            value={format.fill(strip.nextResetIsVerified ? text.reset : text.resetUnverified, { label: strip.nextResetLabel ?? '', time: format.dateTime(strip.nextResetAt) })}
        />
    );
    return (
        <Surface as='section' className='today-advisor__strip' aria-label={text.ariaLabel}>
            {advice.isDemo && <DemoChip />}
            {marketDataWarns && marketData}
            {strip.hasMarketData && strip.marketIsFixture && <Tag severity='warn' value={text.fixtureMarket} />}
            {!strip.nextResetIsVerified && reset}
            <div className='today-advisor__spacer' />
            <Button size='small' variant='outline' disabled={busy} label={text.regenerate} onClick={onRegenerate} />
            <FoldedSection title={text.basis} level='h2' choice={basisChoice} onChoose={onChooseBasis}
                className='today-advisor__basis' summaryClassName='today-advisor__basis-summary'
                titleClassName='today-advisor__basis-title' bodyClassName='today-advisor__basis-body'>
                <Tag severity='secondary' value={format.fill(text.market, { market: strip.marketKey })} />
                {!marketDataWarns && marketData}
                <Tag severity='secondary' value={strip.latestCharacterObservationAt ? format.fill(text.charactersObserved, { time: relative(strip.latestCharacterObservationAt) }) : text.noCharacters} />
                {strip.nextResetIsVerified && reset}
                <Tag severity='secondary' value={format.fill(text.catalog, { version: strip.catalogVersion })} />
                <span className='today-advisor__caption'>{format.fill(text.computed, { time: relative(advice.evaluatedAt), model: advice.modelVersion })}</span>
            </FoldedSection>
        </Surface>
    );
};

const AdviceMetrics = ({ advice }: { advice: Advice }) => {
    const { metrics: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const metrics = advice.metrics;
    return (
        <div className='today-advisor__metrics'>
            <Metric label={text.canDo} value={format.number(metrics.eligibleActions)} hint={format.fill(text.canDoHint, { verify: metrics.verifyFirstActions, blocked: metrics.blockedActions })} />
            <Metric label={text.readyTimers} value={format.number(metrics.readyTimers)} hint={format.fill(text.readyTimersHint, { count: metrics.unknownTimers })} />
            <Metric label={text.sessionPlan} value={format.fill(text.sessionPlanValue, { planned: advice.plan.plannedMinutes, available: advice.plan.availableMinutes })} hint={format.fill(text.sessionPlanHint, { count: advice.plan.steps.length })} />
            <Metric label={text.realizedNet} value={<Money copper={metrics.realizedNetCopper} />} hint={text.realizedNetHint} />
            <Metric label={text.unsoldLoot} value={<Money copper={metrics.estimatedUnsoldLootCopper} />} hint={text.unsoldLootHint} />
        </div>
    );
};

/** What to collect before advice is possible, each step with where to do it and whether it is done. */
export const CollectionSteps = ({ steps }: { steps: Advice['collectionSteps'] }) => {
    const { collect } = useTranslation(todayText);
    return (
        <Panel title={collect.title}>
            <ol className='today-advisor__steps'>
                {steps.map(step => (
                    <li key={step.title}>
                        <div className='today-advisor__step-header'>
                            <span className='today-advisor__step-title'>{step.title}</span>
                            <Tag severity={step.isDone ? 'success' : 'secondary'} value={step.isDone ? collect.done : collect.notYet} />
                            {!step.isDone && <AtlasLinkButton size='small' variant='ghost' to={step.link}>{collect.go}</AtlasLinkButton>}
                        </div>
                        <p className='today-advisor__muted'>{step.detail}</p>
                    </li>
                ))}
            </ol>
        </Panel>
    );
};

const HiddenList = ({ workspaceId, hidden, onChanged }: { workspaceId: Guid; hidden: Hidden[]; onChanged: () => void }) => {
    const { hidden: text, hiddenReason } = useTranslation(todayText);
    const format = useMessageFormat();
    const mail = useMailCollectionText();
    const cap = useInstanceCapText();
    const note = useAdviceNote();
    return hidden.length === 0 ? null : (
        <FoldedPanel title={format.fill(text.title, { count: hidden.length })}>
            {hidden.map(entry => {
                const canRestore = entry.reason === 'dismissed' || entry.reason === 'snoozed' || entry.reason === 'completed';
                const title = note(entry.title);
                return (
                    <div key={entry.key} className='today-advisor__hidden-row'>
                        <span>{entry.key.startsWith('agenda:instance-cap:') ? cap.title() : entry.mailRecipientName ? mail.title(entry.mailRecipientName) : title}<RowEntityCards itemId={entry.itemId} characterId={entry.characterId} characterName={entry.mailRecipientName} title={title} /></span>
                        <Tag severity='secondary' value={entry.until ? format.fill(text.until, { reason: labelOf(hiddenReason, entry.reason), time: format.dateTime(entry.until) }) : labelOf(hiddenReason, entry.reason)} />
                        {canRestore && <RestoreButton workspaceId={workspaceId} activityKey={entry.key} onChanged={onChanged} />}
                    </div>
                );
            })}
        </FoldedPanel>
    );
};

const CalmHiddenList = ({ hidden, limit, onSelect }: { hidden: CalmSelection<Activity>['hidden']; limit: number; onSelect: (key: string) => void }) => {
    const text = useTranslation(calmText);
    const format = useMessageFormat();
    const { forActivity: displayFor } = useActivityText();
    return (
        <details className='today-advisor__calm-hidden'>
            <summary>{format.fill(text.moreHidden, { count: hidden.length })}</summary>
            {hidden.map(({ activity, reason }) => (
                <div key={activity.key} className='today-advisor__hidden-row'>
                    <span>{displayFor(activity).title}</span>
                    <Tag severity='secondary' value={format.fill(text.reason[reason], { limit })} />
                    <Button size='small' variant='ghost' label={text.evidenceLabel} onClick={() => onSelect(activity.key)} />
                </div>
            ))}
        </details>
    );
};

/** How many ranked actions show before the player asks for the rest. */
const firstActions = 3;

const eligibilityFilters = ['all', 'eligible', 'verify-first', 'blocked'];

const todayCharacter = (roster: readonly CharacterDirectoryEntry[], requested: string | null, activities: readonly Activity[], locale?: string) => {
    const characters = roster.map(character => ({ id: character.id.toString(), name: character.name.toString() }));
    const nameMatches = characters.filter(option => option.name === requested);
    // New links use ids. An older name link can select an alt only if the name is unambiguous.
    const character = characters.find(option => option.id === requested) ?? (nameMatches.length === 1 ? nameMatches[0] : undefined);
    const rosterNames = new Set(characters.map(option => option.name));
    const adviceNames = new Set(activities.flatMap(activity => activity.characterName ? [activity.characterName] : []));
    const legacyOptions = [...adviceNames].filter(name => !rosterNames.has(name) || (name === requested && !character));
    const options = [...characters, ...legacyOptions.map(name => ({ id: name, name }))]
        .sort((left, right) => left.name.localeCompare(right.name, locale));
    const value = character?.id ?? (requested && adviceNames.has(requested) ? requested : 'all');
    const matches = (activity: Activity) => character ? activity.characterId?.toString() === character.id
        : !requested || requested === 'all' || activity.characterName === requested;
    return { character, options, value, matches };
};

/** The advisor of the Today page: context strip, metrics, next action, session plan, ranked list and goals. */
export const TodayAdvisor = withViewModel<TodayAdvisorViewModel, { workspaceId: Guid; children?: ReactNode }>(TodayAdvisorViewModel, ({ viewModel: advisor, props: { workspaceId, children } }) => {
    const { advisor: text, steps: stepText, kind: kindLabels, objective: objectiveLabels, eligibility: eligibilityText } = useTranslation(todayText);
    const format = useMessageFormat();
    const { markets, selected: market, select } = useSelectedMarket();
    // Without a delivered market the default price book is read; it has no prices, so they stay unknown.
    const marketKey = market?.key ?? 'default';
    const args = { workspaceId, marketKey };
    const [advice, refresh] = AdviceForWorkspace.use(args);
    const [health] = AllSourceHealth.use();
    const [roster] = CharactersInWorkspace.use({ workspaceId });
    const { revision } = useAccountRevision(workspaceId);
    const [states] = ActivityStatesInWorkspace.use({ workspaceId });
    const [preferences] = PreferencesForWorkspace.use({ workspaceId });
    const [params, setParams] = useSearchParams();
    // Held here so asking for the advice again keeps the section as the player left it.
    const [basisChoice, setBasisChoice] = useState<boolean>();
    const selectedKey = params.get('evidence');
    const setParam = (name: string, value?: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        if (value) next.set(name, value); else next.delete(name);
        return next;
    });
    const setSelectedKey = (key?: string) => setParam('evidence', key);
    const [generate] = GenerateSessionPlan.use();
    const [saved] = PlansInMarket.use({ workspaceId, marketKey });
    const latest = [...saved.data].sort((a,b) => time(b.evaluatedAt) - time(a.evaluatedAt))[0];
    const frontier = params.get('frontier') === '1';
    const kind = params.get('kind') ?? 'all';
    const eligibility = params.get('eligibility') ?? 'all';
    const now = useNow(60000);

    // The advice is computed, not stored: it is asked for again whenever something it reads changes.
    const signature = [
        marketKey,
        Math.floor(now.getTime() / 60000),
        revision,
        ...health.data.map(row => `${row.id}:${time(row.lastAttemptAt)}:${row.consecutiveFailures}`).sort(),
        ...states.data.map(state => `${state.activityKey}:${state.durationMinutes}:${state.isBookmarked}:${state.isDismissed}:${state.dismissalReason ?? ''}:${time(state.snoozedUntil)}:${state.completedOccurrence ?? ''}`),
        ...preferences.data.map(entry => `p:${time(entry.setAt)}`),
    ].join('|');
    const regenerate = () => { refresh(args); };
    useRefreshOn(useDebounced(signature, 100), regenerate);

    const data = advice.isReady && advice.hasData ? advice.data : undefined;
    const activities = data?.activities ?? [];
    const comparisonNote = useAdviceNote(useActivityTitles(activities));
    const { character, options: characters, value: characterFilter, matches: matchesCharacter } = todayCharacter(roster.data, params.get('character'), activities, format.locale);
    // The chosen character stays in the link across refreshes; it is only replaced, with a note, when the loaded data no longer has it.
    const lostCharacter = keptChoice(params.get('character'), characters.flatMap(option => [option.id, option.name]), 'all', roster.isReady && !!data).lost;
    const [chosenKey, setChosenKey] = useState<string>();
    const hero = chooseHeadline(activities, data?.heroKey, chosenKey);
    const alternatives = hero ? headlineAlternatives(activities, hero) : [];
    const selected = activities.find(activity => activity.key === selectedKey);
    const kinds = [...new Set(activities.map(activity => activity.kind))].sort();
    const filtered = activities.filter(activity =>
        (!frontier || activity.onFrontier) && (kind === 'all' || activity.kind === kind) &&
        (eligibility === 'all' || activity.eligibility === eligibility) && matchesCharacter(activity));

    // Calm Today mode shows a few rows in a fixed order; the rest stay listed with the reason they are hidden. Nothing is removed from the advice.
    const calm = useCalmPreference();
    const calmSelection = calm.enabled ? selectCalmToday(filtered, calm.limit, now) : undefined;
    const [showsAll, setShowsAll] = useState(false);
    const canExpand = !calmSelection && filtered.length > firstActions;
    const shown = calmSelection?.visible ?? (showsAll ? filtered : filtered.slice(0, firstActions));

    // Steps mirror what has really resolved; the last one stays current until the advice itself arrives.
    const scanAt = health.data
        .filter(row => row.marketKey === marketKey && row.lastSuccessAt && !row.isFixture)
        .reduce((latest, row) => Math.max(latest, time(row.lastSuccessAt)), 0);
    const progressSteps = stepsFromProgress([
        { key: 'characters', label: roster.isReady ? format.fill(stepText.characters, { count: roster.data.length }) : stepText.charactersLoading, finished: roster.isReady },
        { key: 'prices', label: !health.isReady ? stepText.pricesLoading : scanAt ? format.fill(stepText.prices, { time: format.dateTime(new Date(scanAt)) }) : stepText.noScan, finished: health.isReady, fallback: health.isReady && !scanAt },
        { key: 'ranking', label: stepText.ranking, finished: false },
    ]);

    return <>
        {/* The headline answer comes first. While the advice has not arrived its loading or error state stands in for it, and the page content passed as children still shows. */}
        {data ? (
            <>
                {markets.length > 1 && <MarketSelector markets={markets} selected={market} onSelect={select} />}
                {hero
                    ? <HeroAction activity={hero} comparison={hero.key === data.heroKey ? data.heroComparison.map(comparisonNote) : []} basis={headlineBasis(data.strip, data.isDemo)} statedDefaults={data.statedDefaults.map(comparisonNote)}
                        alternatives={alternatives} onChoose={setChosenKey} onEvidence={() => setSelectedKey(hero.key)} />
                    : !data.hasCharacters && <HeadlineEmpty />}
            </>
        ) : (
            <QueryState isReady={advice.isReady} isPerforming={advice.isPerforming} hasData={advice.hasData} isAuthorized={advice.isAuthorized} isSuccess={advice.isSuccess} steps={progressSteps}>{null}</QueryState>
        )}
        {children}
        <LoginRoute key={workspaceId.toString()} workspaceId={workspaceId} marketKey={marketKey} />
        {data && (
            <>
                    <TopStrip advice={data} onRegenerate={() => advisor.generate(generate, workspaceId, marketKey, text.recordFailure, regenerate)} busy={advice.isPerforming || advisor.busy} basisChoice={basisChoice} onChooseBasis={setBasisChoice} />
                    {advisor.generating.errors.map(error => <div role='alert' key={error}><Message severity='error' text={error} live={false} /></div>)}
                    {latest && <p className='today-advisor__text'><AtlasLink to={`/today/plan/${latest.id}`}>{text.lastPlan}</AtlasLink>{format.fill(text.planStatus, {
                        status: time(latest.validUntil) <= Date.now() ? text.planExpired : latest.inputStamp !== data.inputStamp ? text.planInputsChanged : text.planFresh,
                        time: formatRelative(latest.evaluatedAt, undefined, format.locale),
                    })}</p>}
                    {data.hasCharacters && <AdviceMetrics advice={data} />}
                    {data.hasCharacters && !hero && (
                        <div role='status'><Message severity='info' text={text.noHero} live={false} /></div>
                    )}
                    {(!data.hasCharacters || !hero || data.collectionSteps.some(step => !step.isDone)) && <CollectionSteps steps={data.collectionSteps} />}
                    {data.hasCharacters && <SessionPlanPanel plan={data.plan} activities={activities} />}
                    {(activities.length > 0 || characters.length > 0) && (
                        <Panel title={format.fill(text.ranked, { shown: shown.length, total: activities.length })}>
                            <div className='today-advisor__filters'>
                                <Button size='small' variant='outline' aria-pressed={frontier} label={frontier ? text.showAllTradeOffs : text.bestTradeOffsOnly} onClick={() => setParam('frontier', frontier ? undefined : '1')} />
                                <LabeledDropdown label={text.kind} value={kind} width='200px' onChange={value => setParam('kind', value === 'all' ? undefined : value)}
                                    options={[{ value: 'all', label: text.allKinds }, ...kinds.map(entry => ({ value: entry, label: labelOf(kindLabels, entry) }))]} />
                                <LabeledDropdown label={text.state} value={eligibility} width='160px' onChange={value => setParam('eligibility', value === 'all' ? undefined : value)}
                                    options={eligibilityFilters.map(entry => ({ value: entry, label: entry === 'all' ? text.allStates : labelOf(eligibilityText, entry) }))} />
                                <LabeledDropdown label={text.character} value={characterFilter} width='180px' onChange={value => setParam('character', value === 'all' ? undefined : value)}
                                    options={[{ value: 'all', label: text.allCharacters }, ...characters.map(option => ({ value: option.id, label: option.name }))]} />
                            </div>
                            {lostCharacter && <div role='status'><Message severity='info' text={text.characterGone} live={false} /></div>}
                            {character && <EntityCardTrigger entity={{ kind: 'character', id: character.id }} name={character.name} />}
                            {character && <LoginChecklist compact key={`${workspaceId}:${character.id}`} characterId={character.id} characterName={character.name} workspaceId={workspaceId} advice={data} />}
                            {filtered.length === 0
                                ? <p className='today-advisor__muted'>{text.noMatch}</p>
                                : <ActivityTable activities={shown} onSelect={setSelectedKey} />}
                            {canExpand && <div><Button size='small' variant='outline' aria-expanded={showsAll} onClick={() => setShowsAll(!showsAll)}
                                label={format.fill(showsAll ? text.showFewer : text.showAll, { count: showsAll ? firstActions : filtered.length })} /></div>}
                            {calmSelection && calmSelection.hidden.length > 0 && <CalmHiddenList hidden={calmSelection.hidden} limit={calm.limit} onSelect={setSelectedKey} />}
                        </Panel>
                    )}
                    <ActivityYieldPanel key={workspaceId.toString()} workspaceId={workspaceId} />
                    <HiddenList workspaceId={workspaceId} hidden={data.hidden} onChanged={regenerate} />
                    <GoalsPanel
                        workspaceId={workspaceId} applied={data.preferences} isSaved={data.preferences.isSaved}
                        objectives={data.knownObjectives} kinds={data.knownKinds} objectiveLabels={objectiveLabels} kindLabels={kindLabels} onSaved={regenerate}
                    />
                    <FoldedPanel title={text.downloads}>
                        <AdviceDownload advice={data} />
                        {data.hasCharacters && <RecommendationDownload key={`${workspaceId}:${marketKey}`} workspaceId={workspaceId} marketKey={marketKey} />}
                    </FoldedPanel>
                    <EvidenceDrawer
                        workspaceId={workspaceId} activity={selected} evaluatedAt={data.evaluatedAt} modelVersion={data.modelVersion}
                        onClose={() => setSelectedKey(undefined)} onChanged={() => { setSelectedKey(undefined); regenerate(); }}
                    />
                </>
        )}
    </>;
});
