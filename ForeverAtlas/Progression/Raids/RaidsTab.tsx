// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Button, Checkbox, Surface } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { Link as RouterLink } from 'react-router-dom';
import { RaidCalendarPanel } from './ExportCalendar/RaidCalendarPanel';
import { formatRaidTime } from './raidTime';
import { RaidPlansInWorkspace } from './Plans/Plans';
import { ReadinessForPlan } from './Readiness/Readiness';
import { CatalogContent } from './Journal/Journal';
import { CreateRaidPlan } from './Planning/Planning';
import { RescheduleRaidPlan } from './Rescheduling/Rescheduling';
import { CancelRaidPlan } from './Cancellation/Cancellation';
import { AcknowledgePrepItem } from './PrepAcknowledgement/PrepAcknowledgement';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import {
    CatalogNotice, DemoChip, Notes, Panel, RunError, label, useProgressionLabels, useRunner,
} from '../progressionShared';
import { CommandRunViewModel } from '../CommandRunViewModel';
import { progressionText } from '../progressionText';
import { raidsText } from './raidsText';
import { CombatLogPanel } from '../CombatLogs/CombatLogPanel';
import { NativeCardTable } from '../../Design/NativeCardTable';
import './Raids.css';

const severities = { success: 'success', error: 'danger', warning: 'warn', info: 'info', default: 'secondary' } as const;
export interface RaidCharacterOption {
    id: Guid;
    name: string;
    isDemo: boolean;
}

const browserZone = (): string => Intl.DateTimeFormat().resolvedOptions().timeZone;
const readinessColor = (state: unknown) => Number(state) === 1 ? 'success' as const : Number(state) === 2 ? 'error' as const : Number(state) === 3 ? 'info' as const : 'default' as const;

const PlanReadiness = withViewModel<CommandRunViewModel, { workspaceId: Guid; raidPlanId: Guid }>(CommandRunViewModel, ({ viewModel, props: { workspaceId, raidPlanId } }) => {
    const { readiness: text } = useTranslation(raidsText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const [result, perform] = ReadinessForPlan.use({ workspaceId, raidPlanId });
    const refresh = useCallback(() => { perform({ workspaceId, raidPlanId }); }, [perform, raidPlanId, workspaceId]);
    // A read right after a command can be older than the change, so read again when the live plan has changed.
    const [plans] = RaidPlansInWorkspace.use({ workspaceId });
    const plan = plans.isReady ? plans.data.find(candidate => candidate.id.toString() === raidPlanId.toString()) : undefined;
    useRefreshOn(plan && JSON.stringify(plan), refresh);
    const [acknowledge] = AcknowledgePrepItem.use();
    const { run, error, busy } = useRunner(viewModel, refresh);
    const data = result.isReady && result.hasData ? result.data : undefined;

    const ack = (characterId: unknown, itemKey: string, state: number) => {
        acknowledge.raidPlanId = raidPlanId as never;
        acknowledge.characterId = characterId as never;
        acknowledge.itemKey = itemKey;
        acknowledge.state = state as never;
        run(acknowledge);
    };

    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.contentName} emptyMessage={text.notFound}>
            {data && (
                <div className='raids-stack raids-stack--cozy'>
                    <RunError error={error} />
                    {data.plannedWithCatalogVersion !== data.catalog.version && (
                        <span className='raids-caption raids-warning'>{fillTemplate(text.catalogDiffers, { planned: data.plannedWithCatalogVersion, current: data.catalog.version })}</span>
                    )}
                    {data.characters.map(character => (
                        <div key={character.characterId.toString()} className='raids-stack raids-stack--tight'>
                            <div className='raids-row'>
                                <span className='raids-subheading'>{character.found ? String(character.name) : text.characterNotFound}</span>
                                <DemoChip isDemo={character.isDemo} />
                                <Tag severity={severities[readinessColor(character.overall)]} value={label(labels.readinessStates, character.overall, shared.unknown)} />
                                <span className='raids-caption raids-muted'>{fillTemplate(text.counts, { notReady: character.notReady, unknown: character.unknown, open: character.open })}</span>
                            </div>
                            {character.found && !data.cancelled && <RouterLink className='raids-link'
                                to={{ pathname: '/raid-prep', search: new URLSearchParams({ character: character.characterId.toString(), plan: raidPlanId.toString() }).toString() }}>
                                {fillTemplate(text.characterPrep, { name: String(character.name) })}
                            </RouterLink>}
                            <NativeCardTable aria-label={fillTemplate(text.tableLabel, { name: String(character.name) })} layout='rows'>
                                <tbody>
                                    {character.items.map(item => (
                                        <tr key={item.key}>
                                            <td className='raids-cell raids-cell--category'>{label(labels.prepCategories, item.category, shared.unknown)}</td>
                                            <td>
                                                {item.label}{!item.required && <span className='raids-caption raids-muted'>{text.notRequirement}</span>}
                                                <div className='raids-caption raids-muted'>{item.detail}{item.note ? ` ${item.note}` : ''}</div>
                                            </td>
                                            <td className='raids-cell raids-cell--state'>
                                                <Tag severity={severities[readinessColor(item.state)]} value={label(labels.readinessStates, item.state, shared.unknown)} />
                                                <div className='raids-caption raids-muted'>{item.observed ? text.observed : item.acknowledged != null ? text.yourStatement : text.notObserved}</div>
                                            </td>
                                            <td className='raids-cell raids-cell--actions'>
                                                {item.canAcknowledge && !data.cancelled && (
                                                    <div className='raids-actions'>
                                                        <Button size='small' variant='ghost' disabled={busy || Number(item.acknowledged) === 0 && item.acknowledged != null} onClick={() => ack(character.characterId, item.key, 0)}>{text.done}</Button>
                                                        <Button size='small' variant='ghost' disabled={busy || Number(item.acknowledged) === 1} onClick={() => ack(character.characterId, item.key, 1)}>{text.wontDo}</Button>
                                                        {item.acknowledged != null && <Button size='small' variant='ghost' disabled={busy} onClick={() => ack(character.characterId, item.key, 2)}>{text.clear}</Button>}
                                                    </div>
                                                )}
                                            </td>
                                        </tr>
                                    ))}
                                </tbody>
                            </NativeCardTable>
                        </div>
                    ))}
                    <Notes title={text.notModeled} items={data.notModeled} />
                </div>
            )}
        </QueryState>
    );
});

const CreatePlan = withViewModel<CommandRunViewModel, { workspaceId: Guid; characters: RaidCharacterOption[] }>(CommandRunViewModel, ({ viewModel, props: { workspaceId, characters } }) => {
    const { create: text } = useTranslation(raidsText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const [content] = CatalogContent.use();
    const [create] = CreateRaidPlan.use();
    const contentId = useId();
    const charactersId = useId();
    const [contentKey, setContentKey] = useState('');
    const [when, setWhen] = useState('');
    const [chosen, setChosen] = useState<string[]>([]);
    const done = useCallback(() => { setWhen(''); setChosen([]); }, []);
    const { run, error, busy } = useRunner(viewModel, done);
    const entries = content.data?.entries ?? [];
    const instant = when ? new Date(when) : undefined;
    const valid = !!contentKey && !!instant && !Number.isNaN(instant.getTime()) && chosen.length > 0;

    const submit = () => {
        if (!valid || !instant) return;
        create.workspaceId = workspaceId as never;
        create.content = contentKey as never;
        create.plannedAt = instant;
        create.characters = characters.filter(c => chosen.includes(c.id.toString())).map(c => c.id) as never;
        create.timeZoneId = browserZone();
        run(create);
    };

    return (
        <div className='raids-stack raids-stack--small'>
            <div className='raids-form'>
                <div className='raids-field raids-field--wide'>
                    <label id={`${contentId}-label`} htmlFor={contentId}>{text.content}</label>
                    <Dropdown id={contentId} aria-labelledby={`${contentId}-label`} value={contentKey} onChange={next => setContentKey(next ?? '')}
                        options={entries.map(entry => ({ value: String(entry.key), label: `${entry.name} (${label(labels.contentTypes, entry.type, shared.unknown)})` }))} />
                </div>
                <label className='raids-field'>
                    <span>{fillTemplate(text.when, { zone: browserZone() })}</span>
                    <input type='datetime-local' value={when} onChange={e => setWhen(e.target.value)} />
                </label>
                <div className='raids-field raids-field--wide'>
                    <label id={`${charactersId}-label`} htmlFor={charactersId}>{text.characters}</label>
                    <Dropdown<string[]> id={charactersId} aria-labelledby={`${charactersId}-label`} multiple value={chosen} onChange={next => setChosen(next ?? [])}
                        options={characters.map(c => ({ value: c.id.toString(), label: `${c.name}${c.isDemo ? text.demo : ''}` }))} />
                </div>
                <Button onClick={submit} disabled={busy || !valid}>{text.plan}</Button>
            </div>
            <span className='raids-caption raids-muted'>{text.note}</span>
            <RunError error={error} />
        </div>
    );
});

const emptyCalendarSelection = (workspaceKey: string) => ({ workspaceKey, ids: new Set<string>() });

/** Content journal, raid plans and per-plan readiness. */
export const RaidsTab = withViewModel<CommandRunViewModel, { workspaceId: Guid; isDemo: boolean; characters: RaidCharacterOption[] }>(CommandRunViewModel, ({ viewModel, props: { workspaceId, isDemo, characters } }) => {
    const { tab: text } = useTranslation(raidsText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const { locale } = useMessageFormat();
    const [plans] = RaidPlansInWorkspace.use({ workspaceId });
    const [content] = CatalogContent.use();
    const [reschedule] = RescheduleRaidPlan.use();
    const [cancel] = CancelRaidPlan.use();
    const { run, error, busy } = useRunner(viewModel);
    const [open, setOpen] = useState<string>();
    const [moves, setMoves] = useState<Record<string, string>>({});
    const [readinessVersion, setReadinessVersion] = useState(0);
    const workspaceKey = workspaceId.toString();
    const [calendar, setCalendar] = useState(() => emptyCalendarSelection(workspaceKey));
    if (calendar.workspaceKey !== workspaceKey) setCalendar(emptyCalendarSelection(workspaceKey));

    const sorted = plans.data.filter(plan => plan.workspaceId.toString() === workspaceKey)
        .sort((a, b) => new Date(a.plannedAt).getTime() - new Date(b.plannedAt).getTime());
    const selectedPlans = sorted.filter(plan => calendar.ids.has(plan.id.toString()));
    const plansReady = plans.isAuthorized && plans.isSuccess && plans.hasData && !plans.isPerforming;

    const selectForCalendar = (id: string, checked: boolean) => {
        setCalendar(previous => {
            const ids = new Set(previous.ids);
            if (checked) ids.add(id);
            else ids.delete(id);
            return { ...previous, ids };
        });
    };
    const move = async (id: Guid) => {
        const value = moves[id.toString()];
        const instant = value ? new Date(value) : undefined;
        if (!instant || Number.isNaN(instant.getTime())) return;
        reschedule.raidPlanId = id as never;
        reschedule.plannedAt = instant;
        reschedule.timeZoneId = browserZone();
        if (await run(reschedule)) setReadinessVersion(v => v + 1);
    };
    const cancelPlan = (id: Guid) => {
        cancel.raidPlanId = id as never;
        cancel.reason = 0 as never;
        run(cancel);
    };

    return (
        <div className='raids-stack'>
            <CatalogNotice catalog={content.data?.catalog} />
            <Panel title={text.planRun}>
                <CreatePlan workspaceId={workspaceId} characters={characters} />
            </Panel>
            {!isDemo && <CombatLogPanel key={workspaceId.toString()} workspaceId={workspaceId} characters={characters} />}
            <Panel title={text.plans}>
                <RunError error={error} />
                <QueryState isReady={plans.isReady} isPerforming={plans.isPerforming} hasData={plans.hasData} isAuthorized={plans.isAuthorized} isSuccess={plans.isSuccess} isEmpty={sorted.length === 0} emptyMessage={text.noPlans}>
                    {sorted.map(plan => {
                        const id = plan.id.toString();
                        const start = formatRaidTime(plan.plannedAt, plan.timeZoneId, locale);
                        return (
                            <Surface key={id} as='div' className='raids-card'>
                                <div className='raids-row'>
                                    <h3 className='raids-heading'>{plan.contentName}</h3>
                                    <span className='raids-body'>{start}</span>
                                    <span className='raids-caption raids-muted'>{fillTemplate(text.utc, { time: new Date(plan.plannedAt).toISOString() })}</span>
                                    <Tag severity='secondary' value={fillTemplate(text.characterCount, { count: plan.characters.length })} />
                                    {plan.cancelled && <Tag severity='secondary' value={fillTemplate(text.cancelled, { reason: label(labels.cancelReasons, plan.cancelReason, shared.unknown).toLowerCase() })} />}
                                </div>
                                {plan.history.length > 0 && (
                                    <span className='raids-caption raids-muted'>
                                        {fillTemplate(text.earlier, { times: plan.history.map(change => formatRaidTime(change.plannedAt, change.timeZoneId, locale)).join('; ') })}
                                    </span>
                                )}
                                <div className='raids-row'>
                                    <Button size='small' variant='ghost' onClick={() => setOpen(open === id ? undefined : id)}>{open === id ? text.hideReadiness : text.readiness}</Button>
                                    {!plan.cancelled && (
                                        <>
                                            <label className='raids-field'>
                                                <span>{text.newTime}</span>
                                                <input type='datetime-local' value={moves[id] ?? ''} onChange={e => setMoves(previous => ({ ...previous, [id]: e.target.value }))} />
                                            </label>
                                            <Button size='small' variant='ghost' disabled={busy || !moves[id]} onClick={() => move(plan.id)}>{text.reschedule}</Button>
                                            <Button size='small' variant='ghost' tone='caution' disabled={busy} onClick={() => cancelPlan(plan.id)}>{text.cancelPlan}</Button>
                                        </>
                                    )}
                                    <Checkbox label={text.includeInCalendar} aria-label={fillTemplate(text.includeInCalendarLabel, { content: plan.contentName, start })}
                                        checked={calendar.ids.has(id)} onChange={checked => selectForCalendar(id, checked)} />
                                </div>
                                {open === id && <PlanReadiness key={`${id}-${readinessVersion}`} workspaceId={workspaceId} raidPlanId={plan.id} />}
                            </Surface>
                        );
                    })}
                </QueryState>
            </Panel>
            <RaidCalendarPanel key={workspaceKey} workspaceId={workspaceId} isDemo={isDemo} plans={selectedPlans} plansReady={plansReady} busy={busy} />
            <Panel title={text.journal}>
                <QueryState isReady={content.isReady} isPerforming={content.isPerforming} hasData={content.hasData} isAuthorized={content.isAuthorized} isSuccess={content.isSuccess} isEmpty={(content.data?.entries ?? []).length === 0} emptyMessage={text.noContent}>
                    <NativeCardTable layout='brief' aria-label={text.journal}>
                        <thead>
                            <tr>{Object.values(text.columns).map(h => <th key={h} scope='col'>{h}</th>)}</tr>
                        </thead>
                        <tbody>
                            {(content.data?.entries ?? []).map(entry => (
                                <tr key={String(entry.key)}>
                                    <th scope='row'>{entry.name}{entry.provenance.isFixture && <Tag className='raids-tag-gap' severity='secondary' value={text.fixture} />}</th>
                                    <td>{label(labels.contentTypes, entry.type, shared.unknown)}</td>
                                    <td>{entry.minLevel ?? text.unknown}</td>
                                    <td>{entry.attunementName ?? (entry.attunement ? String(entry.attunement) : text.noneKnown)}</td>
                                    <td>{label(labels.resetRules, entry.reset, shared.unknown)}</td>
                                    <td>{entry.releaseConfirmed && entry.releaseSourceUrl ? <a href={entry.releaseSourceUrl} target='_blank' rel='noreferrer'>{text.confirmed}</a> : text.notConfirmed}</td>
                                    <td>{entry.bosses.join(', ') || text.unknown}</td>
                                </tr>
                            ))}
                        </tbody>
                    </NativeCardTable>
                </QueryState>
            </Panel>
        </div>
    );
});
