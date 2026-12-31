// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { Guid } from '@cratis/fundamentals';
import { ReputationForCharacter, ReputationStateForCharacter } from './Progress/Progress';
import { SetReputationGoal } from './GoalSetting/GoalSetting';
import { CloseReputationGoal } from './GoalClosing/GoalClosing';
import { ReputationSessionsPanel } from './SessionRates/ReputationSessionsPanel';
import { ReputationChart } from './ObservationHistory/ReputationChart';
import { useBuildMarkers } from '../../Accounts/Import/BuildMarkers/useBuildMarkers';
import { ReputationSessionRatesForCharacter } from './SessionRates/SessionRates';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { formatRelative } from '../../Design/format';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { CatalogNotice, DemoChip, Panel, RunError, label, useProgressionLabels, useRunner } from '../progressionShared';
import { CommandRunViewModel } from '../CommandRunViewModel';
import { progressionText } from '../progressionText';
import { reputationText } from './reputationText';
import { TurnInsForCharacter } from './TurnIns/Planning/Planning';
import { TurnInCard } from './TurnIns/TurnInCard';
import { turnInText } from './TurnIns/turnInText';
import './Reputation.css';

const goalOptions = (standings: Record<number, string>) => goalTargets.map(value => ({ value, label: standings[value] }));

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
            <p className='reputation-body reputation-muted'>{text.note}</p>
            <ul className='reputation-list'>
                {observed.map((row, index) => (
                    <li key={index}>
                        <span className='reputation-body'>
                            {fillTemplate(text.line, { name: row.name ?? (row.factionId != null ? fillTemplate(text.faction, { id: row.factionId }) : text.unnamed), standing: label(labels.standings, standingRank(row.standingId), shared.unknown) })}
                        </span>
                    </li>
                ))}
            </ul>
        </Panel>
    );
};

/** Standing, goals and repeatable sources per faction for one character. */
export const ReputationTab = withViewModel<CommandRunViewModel, { workspaceId: Guid; characterId: Guid }>(CommandRunViewModel, ({ viewModel, props: { workspaceId, characterId } }) => {
    const { locale } = useMessageFormat();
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
    // A read right after a command can be older than the change, so read again when the live state has changed.
    const [standing] = ReputationStateForCharacter.use({ characterId });
    useRefreshOn(standing.isReady ? JSON.stringify(standing.data) : undefined, refresh);
    const [setGoal] = SetReputationGoal.use();
    const [closeGoal] = CloseReputationGoal.use();
    const { run, error, busy } = useRunner(viewModel, refresh);
    const [targets, setTargets] = useState<Record<string, number>>({});
    const data = result.isReady && result.hasData ? result.data : undefined;
    const targetId = useId();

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
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage={text.notFound}>
            {data && (
                <div className='reputation-stack'>
                    <ObservedStandings rows={data.standings} />
                    <CatalogNotice catalog={data.catalog} />
                    <ReputationChart key={`${workspaceId}:${characterId}`} workspaceId={workspaceId} characterId={characterId}
                        names={new Map([
                            ...data.factions.map(faction => [Number(faction.faction), faction.name] as const),
                            ...data.standings.flatMap(row => row.factionId != null && row.name ? [[row.factionId, row.name] as const] : []),
                        ])} />
                    <Panel title={text.title} action={
                        <div className='reputation-row'>
                            <DemoChip isDemo={data.isDemo} />
                            <span className='reputation-body reputation-muted'>{fillTemplate(text.observedAt, { when: data.observedAt ? formatRelative(data.observedAt, undefined, locale) : text.never })}</span>
                            <CompletenessChip completeness={data.completeness} />
                        </div>
                    }>
                        <RunError error={error} />
                        {data.factions.map(faction => {
                            const key = String(faction.faction);
                            const factionId = Number(key);
                            const plan = plans.find(candidate => candidate.recipe.factionId === factionId);
                            const target = targets[key] ?? 6;
                            const sessionRate = sessionData?.goals.find(rate => String(rate.faction) === key);
                            return (
                                <Surface key={key} as='div' className='reputation-card'>
                                    <div className='reputation-row'>
                                        <h3 className='reputation-heading'>{faction.name}</h3>
                                        <Tag severity={faction.observed ? 'secondary' : 'contrast'} value={faction.observed ? label(labels.standings, faction.standing, shared.unknown) : text.notObserved} />
                                        {faction.observed && faction.value != null && <span className='reputation-body'>{faction.value}{faction.max != null ? fillTemplate(text.of, { max: faction.max }) : ''}</span>}
                                        {faction.goalTarget != null && <Tag severity={faction.goalReached ? 'success' : 'info'} value={`${fillTemplate(text.goal, { standing: label(labels.standings, faction.goalTarget, shared.unknown) })}${faction.goalReached ? text.reached : ''}`} />}
                                    </div>
                                    {faction.goalTarget != null && !faction.goalReached && (
                                        <p className='reputation-body'>
                                            {faction.remainingToGoal != null ? fillTemplate(text.remaining, { amount: faction.remainingToGoal }) : faction.remainingUnknownReason ?? text.remainingUnknown}
                                        </p>
                                    )}
                                    {!data.isDemo && faction.goalTarget != null && (
                                        <QueryState isReady={sessionRates.isReady} isPerforming={sessionRates.isPerforming} hasData={sessionRates.hasData}
                                            isAuthorized={sessionRates.isAuthorized} isSuccess={sessionRates.isSuccess}>
                                            {sessionRate && sessionData && (
                                                <ReputationSessionsPanel workspaceId={workspaceId} characterId={characterId} rate={sessionRate}
                                                    available={sessionData.availableSessions} reached={faction.goalReached} markers={markers} />
                                            )}
                                        </QueryState>
                                    )}
                                    {faction.sources.map(source => (
                                        <p key={source.key} className='reputation-body reputation-muted'>
                                            {fillTemplate(text.source, { description: source.description, evidence: label(labels.evidenceLabels, source.evidence, shared.unknown), frequency: source.repeatable ? text.repeatable : text.once })}
                                            {source.reputationPerCompletion != null ? fillTemplate(text.perCompletion, { amount: source.reputationPerCompletion }) : text.amountUnknown}
                                            {source.completionsNeeded != null ? fillTemplate(text.completions, { count: source.completionsNeeded }) : ''}
                                            {source.minutesNeeded != null ? fillTemplate(text.minutes, { minutes: source.minutesNeeded }) : ''}
                                            {source.usable === false ? text.notUsable : ''}
                                            {source.note ? fillTemplate(text.note, { note: source.note }) : ''}
                                        </p>
                                    ))}
                                    {faction.sources.length === 0 && <p className='reputation-body reputation-muted'>{text.noSources}</p>}
                                    <div className='reputation-row'>
                                        <div className='reputation-field'>
                                            <label id={`${targetId}-${key}-label`} htmlFor={`${targetId}-${key}`}>{text.target}</label>
                                            <Dropdown<number> id={`${targetId}-${key}`} aria-labelledby={`${targetId}-${key}-label`} value={target}
                                                options={goalOptions(labels.standings)} optionValue='value' optionLabel='label'
                                                onChange={next => { if (next != null) setTargets(previous => ({ ...previous, [key]: next })); }} />
                                        </div>
                                        <Button size='small' disabled={busy} onClick={() => set(faction.faction, target)}>{faction.goalTarget != null ? text.changeGoal : text.setGoal}</Button>
                                        {faction.goalTarget != null && <Button size='small' disabled={busy} onClick={() => close(faction.faction)}>{text.closeGoal}</Button>}
                                    </div>
                                    {!data.isDemo && factionId > 0 && turnIns.isSuccess && turnInData && (
                                        <TurnInCard workspaceId={workspaceId} characterId={characterId} factionId={factionId} plan={plan} />
                                    )}
                                </Surface>
                            );
                        })}
                        {!data.isDemo && plans.filter(plan => !data.factions.some(faction => Number(faction.faction) === plan.recipe.factionId)).map(plan => (
                            <Surface key={plan.recipe.factionId} as='div' className='reputation-card'>
                                <h3 className='reputation-heading'>{fillTemplate(turnIn.factionNumber, { id: plan.recipe.factionId })}</h3>
                                <TurnInCard workspaceId={workspaceId} characterId={characterId} factionId={plan.recipe.factionId} plan={plan} />
                            </Surface>
                        ))}
                    </Panel>
                </div>
            )}
        </QueryState>
    );
});
