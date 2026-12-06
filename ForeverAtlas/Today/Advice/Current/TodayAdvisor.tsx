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
import { useSearchParams } from 'react-router-dom';
import { GenerateSessionPlan, PlansInMarket } from '../../Sessions/Generate/Generate';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AdviceForWorkspace } from './Current';
import { Activity, Advice, Hidden } from './adviceTypes';
import { ActivityTable, EvidenceDrawer, HeroAction, RowEntityCards, SessionPlanPanel } from './ActivityViews';
import { useMailCollectionText } from './useMailCollectionText';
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
import { DemoChip, Metric, Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useDebounced } from '../../../Design/useDebounced';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { labelOf, todayText } from '../../todayText';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';

const time = (value: Date | string | undefined) => value ? new Date(value).getTime() : 0;

const TopStrip = ({ advice, onRegenerate, busy }: { advice: Advice; onRegenerate: () => void; busy: boolean }) => {
    const { strip: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const strip = advice.strip;
    const relative = (value: Date | string | undefined) => formatRelative(value, undefined, format.locale);
    return (
        <Paper variant='outlined' sx={{ p: 1.5, display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }} component='section' aria-label={text.ariaLabel}>
            {advice.isDemo && <DemoChip />}
            <Chip size='small' variant='outlined' label={format.fill(text.market, { market: strip.marketKey })} />
            {strip.hasMarketData
                ? <Chip size='small' variant='outlined' color={strip.marketIsStale ? 'warning' : 'default'} label={format.fill(strip.marketIsStale ? text.marketDataStale : text.marketData, { time: relative(strip.marketDataAt) })} />
                : <Chip size='small' variant='outlined' color='warning' label={text.noMarketData} />}
            {strip.hasMarketData && strip.marketIsFixture && <Chip size='small' variant='outlined' color='warning' label={text.fixtureMarket} />}
            <Chip size='small' variant='outlined' label={strip.latestCharacterObservationAt ? format.fill(text.charactersObserved, { time: relative(strip.latestCharacterObservationAt) }) : text.noCharacters} />
            {strip.nextResetAt && (
                <Chip
                    size='small' variant='outlined'
                    label={format.fill(strip.nextResetIsVerified ? text.reset : text.resetUnverified, { label: strip.nextResetLabel, time: format.dateTime(strip.nextResetAt) })}
                />
            )}
            <Chip size='small' variant='outlined' label={format.fill(text.catalog, { version: strip.catalogVersion })} />
            <Box sx={{ flexGrow: 1 }} />
            <Typography variant='caption' color='text.secondary'>{format.fill(text.computed, { time: relative(advice.evaluatedAt), model: advice.modelVersion })}</Typography>
            <Button size='small' variant='outlined' disabled={busy} onClick={onRegenerate}>{text.regenerate}</Button>
        </Paper>
    );
};

const AdviceMetrics = ({ advice }: { advice: Advice }) => {
    const { metrics: text } = useTranslation(todayText);
    const format = useMessageFormat();
    const metrics = advice.metrics;
    return (
        <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
            <Metric label={text.canDo} value={format.number(metrics.eligibleActions)} hint={format.fill(text.canDoHint, { verify: metrics.verifyFirstActions, blocked: metrics.blockedActions })} />
            <Metric label={text.readyTimers} value={format.number(metrics.readyTimers)} hint={format.fill(text.readyTimersHint, { count: metrics.unknownTimers })} />
            <Metric label={text.sessionPlan} value={format.fill(text.sessionPlanValue, { planned: advice.plan.plannedMinutes, available: advice.plan.availableMinutes })} hint={format.fill(text.sessionPlanHint, { count: advice.plan.steps.length })} />
            <Metric label={text.realizedNet} value={<Money copper={metrics.realizedNetCopper} />} hint={text.realizedNetHint} />
            <Metric label={text.unsoldLoot} value={<Money copper={metrics.estimatedUnsoldLootCopper} />} hint={text.unsoldLootHint} />
        </Box>
    );
};

/** What to collect before advice is possible, each step with where to do it and whether it is done. */
export const CollectionSteps = ({ steps }: { steps: Advice['collectionSteps'] }) => {
    const { collect } = useTranslation(todayText);
    return (
        <Panel title={collect.title}>
            <Box component='ol' sx={{ m: 0, pl: 2.5, display: 'flex', flexDirection: 'column', gap: 1 }}>
                {steps.map(step => (
                    <Box component='li' key={step.title}>
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                            <Typography variant='body2' sx={{ fontWeight: 600 }}>{step.title}</Typography>
                            <Chip size='small' variant='outlined' color={step.isDone ? 'success' : 'default'} label={step.isDone ? collect.done : collect.notYet} />
                            {!step.isDone && <Button size='small' component={RouterLink} to={step.link}>{collect.go}</Button>}
                        </Box>
                        <Typography variant='body2' color='text.secondary'>{step.detail}</Typography>
                    </Box>
                ))}
            </Box>
        </Panel>
    );
};

const HiddenList = ({ workspaceId, hidden, onChanged }: { workspaceId: Guid; hidden: Hidden[]; onChanged: () => void }) => {
    const { hidden: text, hiddenReason } = useTranslation(todayText);
    const format = useMessageFormat();
    const mail = useMailCollectionText();
    const cap = useInstanceCapText();
    return hidden.length === 0 ? null : (
        <Panel title={format.fill(text.title, { count: hidden.length })}>
            {hidden.map(entry => {
                const canRestore = entry.reason === 'dismissed' || entry.reason === 'snoozed' || entry.reason === 'completed';
                return (
                    <Box key={entry.key} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', py: 0.25 }}>
                        <Typography variant='body2' sx={{ overflowWrap: 'anywhere' }}>{entry.key.startsWith('agenda:instance-cap:') ? cap.title() : entry.mailRecipientName ? mail.title(entry.mailRecipientName) : entry.title}<RowEntityCards itemId={entry.itemId} characterId={entry.characterId} characterName={entry.mailRecipientName} title={entry.title} /></Typography>
                        <Chip size='small' variant='outlined' label={entry.until ? format.fill(text.until, { reason: labelOf(hiddenReason, entry.reason), time: format.dateTime(entry.until) }) : labelOf(hiddenReason, entry.reason)} />
                        {canRestore && <RestoreButton workspaceId={workspaceId} activityKey={entry.key} onChanged={onChanged} />}
                    </Box>
                );
            })}
        </Panel>
    );
};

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
export const TodayAdvisor = ({ workspaceId }: { workspaceId: Guid }) => {
    const { advisor: text, kind: kindLabels, objective: objectiveLabels, eligibility: eligibilityText } = useTranslation(todayText);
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
    const selectedKey = params.get('evidence');
    const setParam = (name: string, value?: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        if (value) next.set(name, value); else next.delete(name);
        return next;
    });
    const setSelectedKey = (key?: string) => setParam('evidence', key);
    const [generate] = GenerateSessionPlan.use();
    const [saved] = PlansInMarket.use({ workspaceId, marketKey });
    const runner = useCommandRunner(text.recordFailure);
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
        ...states.data.map(state => `${state.activityKey}:${state.durationMinutes}:${state.isBookmarked}:${state.isDismissed}:${time(state.snoozedUntil)}:${state.completedOccurrence ?? ''}`),
        ...preferences.data.map(entry => `p:${time(entry.setAt)}`),
    ].join('|');
    const regenerate = () => { refresh(args); };
    useRefreshOn(useDebounced(signature, 100), regenerate);

    const data = advice.hasData ? advice.data : undefined;
    const activities = data?.activities ?? [];
    const { character, options: characters, value: characterFilter, matches: matchesCharacter } = todayCharacter(roster.data, params.get('character'), activities, format.locale);
    const hero = activities.find(activity => activity.key === data?.heroKey);
    const selected = activities.find(activity => activity.key === selectedKey);
    const kinds = [...new Set(activities.map(activity => activity.kind))].sort();
    const filtered = activities.filter(activity =>
        (!frontier || activity.onFrontier) && (kind === 'all' || activity.kind === kind) &&
        (eligibility === 'all' || activity.eligibility === eligibility) && matchesCharacter(activity));

    return <>
        <LoginRoute key={workspaceId.toString()} workspaceId={workspaceId} marketKey={marketKey} />
        <QueryState isPerforming={advice.isPerforming} hasData={advice.hasData} isAuthorized={advice.isAuthorized} isSuccess={advice.isSuccess}>
            {data && (
                <>
                    <TopStrip advice={data} onRegenerate={() => runner.run(() => {
                        generate.workspaceId = workspaceId; generate.marketKey = marketKey; return generate.execute();
                    }).then(ok => { if (ok) regenerate(); })} busy={advice.isPerforming || runner.busy} />
                    {runner.errors.map(error => <Alert severity='error' key={error}>{error}</Alert>)}
                    {latest && <Typography variant='body2'><RouterLink to={`/today/plan/${latest.id}`}>{text.lastPlan}</RouterLink>{format.fill(text.planStatus, {
                        status: time(latest.validUntil) <= Date.now() ? text.planExpired : latest.inputStamp !== data.inputStamp ? text.planInputsChanged : text.planFresh,
                        time: formatRelative(latest.evaluatedAt, undefined, format.locale),
                    })}</Typography>}
                    {markets.length > 1 && <MarketSelector markets={markets} selected={market} onSelect={select} />}
                    {!data.hasCharacters && (
                        <Alert severity='info' variant='outlined'>
                            {text.noCharacters}
                        </Alert>
                    )}
                    {data.hasCharacters && <AdviceMetrics advice={data} />}
                    {hero && <HeroAction activity={hero} comparison={data.heroComparison} onEvidence={() => setSelectedKey(hero.key)} />}
                    {data.hasCharacters && !hero && (
                        <Alert severity='info' variant='outlined'>
                            {text.noHero}
                        </Alert>
                    )}
                    {(!data.hasCharacters || !hero || data.collectionSteps.some(step => !step.isDone)) && <CollectionSteps steps={data.collectionSteps} />}
                    {data.hasCharacters && <SessionPlanPanel plan={data.plan} activities={activities} />}
                    <AdviceDownload advice={data} />
                    {data.hasCharacters && <RecommendationDownload key={`${workspaceId}:${marketKey}`} workspaceId={workspaceId} marketKey={marketKey} />}
                    {(activities.length > 0 || characters.length > 0) && (
                        <Panel title={format.fill(text.ranked, { shown: filtered.length, total: activities.length })}>
                            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', mb: 1.5 }}>
                                <Button size='small' aria-pressed={frontier} onClick={() => setParam('frontier', frontier ? undefined : '1')}>{frontier ? text.showAllTradeOffs : text.bestTradeOffsOnly}</Button>
                                <TextField select size='small' label={text.kind} value={kind} onChange={event => setParam('kind', event.target.value === 'all' ? undefined : event.target.value)} sx={{ minWidth: 200 }}>
                                    <MenuItem value='all'>{text.allKinds}</MenuItem>
                                    {kinds.map(entry => <MenuItem key={entry} value={entry}>{labelOf(kindLabels, entry)}</MenuItem>)}
                                </TextField>
                                <TextField select size='small' label={text.state} value={eligibility} onChange={event => setParam('eligibility', event.target.value === 'all' ? undefined : event.target.value)} sx={{ minWidth: 160 }}>
                                    {eligibilityFilters.map(entry => <MenuItem key={entry} value={entry}>{entry === 'all' ? text.allStates : labelOf(eligibilityText, entry)}</MenuItem>)}
                                </TextField>
                                <TextField select size='small' label={text.character} value={characterFilter} onChange={event => setParam('character', event.target.value === 'all' ? undefined : event.target.value)} sx={{ minWidth: 180 }}>
                                    <MenuItem value='all'>{text.allCharacters}</MenuItem>
                                    {characters.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
                                </TextField>
                            </Box>
                            {character && <EntityCardTrigger entity={{ kind: 'character', id: character.id }} name={character.name} />}
                            {character && <LoginChecklist compact key={`${workspaceId}:${character.id}`} characterId={character.id} characterName={character.name} workspaceId={workspaceId} advice={data} />}
                            {filtered.length === 0
                                ? <Typography variant='body2' color='text.secondary'>{text.noMatch}</Typography>
                                : <ActivityTable activities={filtered} onSelect={setSelectedKey} />}
                        </Panel>
                    )}
                    <ActivityYieldPanel key={workspaceId.toString()} workspaceId={workspaceId} />
                    <HiddenList workspaceId={workspaceId} hidden={data.hidden} onChanged={regenerate} />
                    <GoalsPanel
                        workspaceId={workspaceId} applied={data.preferences} isSaved={data.preferences.isSaved}
                        objectives={data.knownObjectives} kinds={data.knownKinds} objectiveLabels={objectiveLabels} kindLabels={kindLabels} onSaved={regenerate}
                    />
                    <EvidenceDrawer
                        workspaceId={workspaceId} activity={selected} evaluatedAt={data.evaluatedAt} modelVersion={data.modelVersion}
                        onClose={() => setSelectedKey(undefined)} onChanged={() => { setSelectedKey(undefined); regenerate(); }}
                    />
                </>
            )}
        </QueryState>
    </>;
};
