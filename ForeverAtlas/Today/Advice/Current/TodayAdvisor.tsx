// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useNow } from '../../../Agenda/useNow';
import { useSearchParams } from 'react-router-dom';
import { GenerateSessionPlan, PlansInMarket } from '../../Sessions/Generate/Generate';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, Chip, MenuItem, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { AdviceForWorkspace } from './Current';
import { Advice, Hidden, hiddenLabels, kindLabels, objectiveLabels } from './adviceTypes';
import { ActivityTable, EvidenceDrawer, HeroAction, SessionPlanPanel } from './ActivityViews';
import { RestoreButton } from '../../Actions/ActivityActions';
import { ActivityStatesInWorkspace } from '../../Actions/Listing/Listing';
import { GoalsPanel } from '../../Preferences/Setting/GoalsPanel';
import { AdviceDownload } from '../../Export/Advice/AdviceDownload';
import { RecommendationDownload } from '../../Export/Recommendations/RecommendationDownload';
import { PreferencesForWorkspace } from '../../Preferences/Setting/Setting';
import { useAccountRevision } from '../../../Inventory/Holdings/useAccountRevision';
import { useSelectedMarket } from '../../../Market/useSelectedMarket';
import { MarketSelector } from '../../../Market/MarketSelector';
import { DemoChip, Metric, Money, Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { formatRelative } from '../../../Design/format';

const time = (value: Date | string | undefined) => value ? new Date(value).getTime() : 0;

const TopStrip = ({ advice, onRegenerate, busy }: { advice: Advice; onRegenerate: () => void; busy: boolean }) => {
    const strip = advice.strip;
    return (
        <Paper variant='outlined' sx={{ p: 1.5, display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }} component='section' aria-label='Advice context'>
            {advice.isDemo && <DemoChip />}
            <Chip size='small' variant='outlined' label={`Market: ${strip.marketKey}`} />
            {strip.hasMarketData
                ? <Chip size='small' variant='outlined' color={strip.marketIsStale ? 'warning' : 'default'} label={`Market data ${formatRelative(strip.marketDataAt)}${strip.marketIsStale ? ' · stale' : ''}`} />
                : <Chip size='small' variant='outlined' color='warning' label='No market data: prices unknown' />}
            {strip.hasMarketData && strip.marketIsFixture && <Chip size='small' variant='outlined' color='warning' label='Fixture market, not live' />}
            <Chip size='small' variant='outlined' label={strip.latestCharacterObservationAt ? `Characters observed ${formatRelative(strip.latestCharacterObservationAt)}` : 'No characters observed'} />
            {strip.nextResetAt && (
                <Chip
                    size='small' variant='outlined'
                    label={`${strip.nextResetLabel}: ${new Date(strip.nextResetAt).toLocaleString()}${strip.nextResetIsVerified ? '' : ' · unverified'}`}
                />
            )}
            <Chip size='small' variant='outlined' label={`Catalog ${strip.catalogVersion}`} />
            <Box sx={{ flexGrow: 1 }} />
            <Typography variant='caption' color='text.secondary'>Computed {formatRelative(advice.evaluatedAt)} · {advice.modelVersion}</Typography>
            <Button size='small' variant='outlined' disabled={busy} onClick={onRegenerate}>Regenerate</Button>
        </Paper>
    );
};

const AdviceMetrics = ({ advice }: { advice: Advice }) => {
    const metrics = advice.metrics;
    return (
        <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
            <Metric label='Can do now' value={metrics.eligibleActions} hint={`${metrics.verifyFirstActions} to verify first · ${metrics.blockedActions} blocked`} />
            <Metric label='Ready timers' value={metrics.readyTimers} hint={`${metrics.unknownTimers} with an unknown or stale state`} />
            <Metric label='Session plan' value={`${advice.plan.plannedMinutes} of ${advice.plan.availableMinutes} min`} hint={`${advice.plan.steps.length} steps`} />
            <Metric label='Realized net' value={<Money copper={metrics.realizedNetCopper} />} hint='Recorded cash flows only' />
            <Metric label='Unsold farm loot' value={<Money copper={metrics.estimatedUnsoldLootCopper} />} hint='Estimate; not part of the realized net' />
        </Box>
    );
};

/** What to collect before advice is possible, each step with where to do it and whether it is done. */
export const CollectionSteps = ({ steps }: { steps: Advice['collectionSteps'] }) => (
    <Panel title='What to collect next'>
        <Box component='ol' sx={{ m: 0, pl: 2.5, display: 'flex', flexDirection: 'column', gap: 1 }}>
            {steps.map(step => (
                <Box component='li' key={step.title}>
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                        <Typography variant='body2' sx={{ fontWeight: 600 }}>{step.title}</Typography>
                        <Chip size='small' variant='outlined' color={step.isDone ? 'success' : 'default'} label={step.isDone ? 'Done' : 'Not yet'} />
                        {!step.isDone && <Button size='small' component={RouterLink} to={step.link}>Go</Button>}
                    </Box>
                    <Typography variant='body2' color='text.secondary'>{step.detail}</Typography>
                </Box>
            ))}
        </Box>
    </Panel>
);

const HiddenList = ({ workspaceId, hidden, onChanged }: { workspaceId: Guid; hidden: Hidden[]; onChanged: () => void }) => hidden.length === 0 ? null : (
    <Panel title={`Not shown (${hidden.length})`}>
        {hidden.map(entry => {
            const canRestore = entry.reason === 'dismissed' || entry.reason === 'snoozed' || entry.reason === 'completed';
            return (
                <Box key={entry.key} sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap', py: 0.25 }}>
                    <Typography variant='body2'>{entry.title}</Typography>
                    <Chip size='small' variant='outlined' label={`${hiddenLabels[entry.reason] ?? entry.reason}${entry.until ? ` until ${new Date(entry.until).toLocaleString()}` : ''}`} />
                    {canRestore && <RestoreButton workspaceId={workspaceId} activityKey={entry.key} onChanged={onChanged} />}
                </Box>
            );
        })}
    </Panel>
);

const eligibilityFilters = [
    { value: 'all', label: 'All states' },
    { value: 'eligible', label: 'Can do now' },
    { value: 'verify-first', label: 'Verify first' },
    { value: 'blocked', label: 'Blocked' },
];

/** The advisor of the Today page: context strip, metrics, next action, session plan, ranked list and goals. */
export const TodayAdvisor = ({ workspaceId }: { workspaceId: Guid }) => {
    const { markets, selected: market, select } = useSelectedMarket();
    // Without a delivered market the default price book is read; it has no prices, so they stay unknown.
    const marketKey = market?.key ?? 'default';
    const args = { workspaceId, marketKey };
    const [advice, refresh] = AdviceForWorkspace.use(args);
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
    const runner = useCommandRunner('Could not record the session plan.');
    const latest = [...saved.data].sort((a,b) => time(b.evaluatedAt) - time(a.evaluatedAt))[0];
    const frontier = params.get('frontier') === '1';
    const kind = params.get('kind') ?? 'all';
    const eligibility = params.get('eligibility') ?? 'all';
    const character = params.get('character') ?? 'all';
    const now = useNow(60000);

    // The advice is computed, not stored: it is asked for again whenever something it reads changes.
    const signature = [
        marketKey,
        Math.floor(now.getTime() / 60000),
        revision,
        ...states.data.map(state => `${state.activityKey}:${state.durationMinutes}:${state.isBookmarked}:${state.isDismissed}:${time(state.snoozedUntil)}:${state.completedOccurrence ?? ''}`),
        ...preferences.data.map(entry => `p:${time(entry.setAt)}`),
    ].join('|');
    const regenerate = () => { refresh(args); };
    useRefreshOn(signature, regenerate);

    const data = advice.hasData ? advice.data : undefined;
    const activities = data?.activities ?? [];
    const hero = activities.find(activity => activity.key === data?.heroKey);
    const selected = activities.find(activity => activity.key === selectedKey);
    const characters = [...new Set(activities.map(activity => activity.characterName).filter((name): name is string => !!name))].sort();
    const kinds = [...new Set(activities.map(activity => activity.kind))].sort();
    const filtered = activities.filter(activity =>
        (!frontier || activity.onFrontier) && (kind === 'all' || activity.kind === kind) &&
        (eligibility === 'all' || activity.eligibility === eligibility) &&
        (character === 'all' || activity.characterName === character));

    return (
        <QueryState isPerforming={advice.isPerforming} hasData={advice.hasData} isAuthorized={advice.isAuthorized} isSuccess={advice.isSuccess}>
            {data && (
                <>
                    <TopStrip advice={data} onRegenerate={() => runner.run(() => {
                        generate.workspaceId = workspaceId; generate.marketKey = marketKey; return generate.execute();
                    }).then(ok => { if (ok) regenerate(); })} busy={advice.isPerforming || runner.busy} />
                    {runner.errors.map(error => <Alert severity='error' key={error}>{error}</Alert>)}
                    {latest && <Typography variant='body2'><RouterLink to={`/today/plan/${latest.id}`}>Last generated plan</RouterLink>: {time(latest.validUntil) <= Date.now() ? 'Expired' : latest.inputStamp !== data.inputStamp ? 'Inputs changed — regenerate to save the new plan' : 'Fresh'} · {formatRelative(latest.evaluatedAt)}</Typography>}
                    {markets.length > 1 && <MarketSelector markets={markets} selected={market} onSelect={select} />}
                    {!data.hasCharacters && (
                        <Alert severity='info' variant='outlined'>
                            No characters have been observed in this workspace, so there is nothing to rank yet. Nothing below is filled in with sample numbers.
                        </Alert>
                    )}
                    {data.hasCharacters && <AdviceMetrics advice={data} />}
                    {hero && <HeroAction activity={hero} comparison={data.heroComparison} onEvidence={() => setSelectedKey(hero.key)} />}
                    {data.hasCharacters && !hero && (
                        <Alert severity='info' variant='outlined'>
                            Nothing can be recommended as a next action right now: no activity has all of its prerequisites known and met. The steps and the list below show what to verify or collect.
                        </Alert>
                    )}
                    {(!data.hasCharacters || !hero || data.collectionSteps.some(step => !step.isDone)) && <CollectionSteps steps={data.collectionSteps} />}
                    {data.hasCharacters && <SessionPlanPanel plan={data.plan} />}
                    <AdviceDownload advice={data} />
                    {data.hasCharacters && <RecommendationDownload key={`${workspaceId}:${marketKey}`} workspaceId={workspaceId} marketKey={marketKey} />}
                    {activities.length > 0 && (
                        <Panel title={`Ranked actions (${filtered.length} of ${activities.length})`}>
                            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', mb: 1.5 }}>
                                <Button size='small' aria-pressed={frontier} onClick={() => setParam('frontier', frontier ? undefined : '1')}>{frontier ? 'Show all trade-offs' : 'Best trade-offs only'}</Button>
                                <TextField select size='small' label='Kind' value={kind} onChange={event => setParam('kind', event.target.value === 'all' ? undefined : event.target.value)} sx={{ minWidth: 200 }}>
                                    <MenuItem value='all'>All kinds</MenuItem>
                                    {kinds.map(entry => <MenuItem key={entry} value={entry}>{kindLabels[entry] ?? entry}</MenuItem>)}
                                </TextField>
                                <TextField select size='small' label='State' value={eligibility} onChange={event => setParam('eligibility', event.target.value === 'all' ? undefined : event.target.value)} sx={{ minWidth: 160 }}>
                                    {eligibilityFilters.map(entry => <MenuItem key={entry.value} value={entry.value}>{entry.label}</MenuItem>)}
                                </TextField>
                                <TextField select size='small' label='Character' value={character} onChange={event => setParam('character', event.target.value === 'all' ? undefined : event.target.value)} sx={{ minWidth: 180 }}>
                                    <MenuItem value='all'>All characters</MenuItem>
                                    {characters.map(name => <MenuItem key={name} value={name}>{name}</MenuItem>)}
                                </TextField>
                            </Box>
                            {filtered.length === 0
                                ? <Typography variant='body2' color='text.secondary'>No action matches these filters.</Typography>
                                : <ActivityTable activities={filtered} onSelect={setSelectedKey} />}
                        </Panel>
                    )}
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
    );
};
