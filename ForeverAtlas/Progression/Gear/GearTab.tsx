// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useEffect, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, NumberInput, Tabs, TextInput } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../Localization/fillTemplate';
import { ServerNote, translateNote } from '../../Localization/translateNote';
import { UpgradesForCharacter } from './Upgrades/Upgrades';
import { GearPlanForCharacter } from './Plan/GearGoalSlotRestored';
import { SelectTargetBuild } from './BuildSelection/BuildSelection';
import { SetGearUpgradeGoal } from './GoalSetting/GoalSetting';
import { CloseGearUpgradeGoal } from './GoalClosing/GoalClosing';
import { SaveCustomStatWeights, WeightSetsInWorkspace } from './WeightSets/WeightSets';
import { ActiveCatalog } from '../Catalog/Versions/Versions';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { useBreakpointDown } from '../../Design/useMediaQuery';
import { useScrollToAnchor } from '../../Design/useScrollToAnchor';
import { FoldedSection } from '../../Design/FoldedSection';
import { isUnsavedDraft, type SectionSign } from '../../Design/fold';
import { SectionSignTag } from '../../Design/SectionSignTag';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useTranslatedNote } from '../../Localization/useTranslatedNote';
import { acquisitionNoteText, acquisitionValueKinds } from './Acquisition/acquisitionNoteText';
import {
    CatalogNotice, DemoChip, Notes, Panel, RunError, copperOrUnknown, label, minutesRange, stateSeverity, useProgressionLabels, useRunner,
} from '../progressionShared';
import { CommandRunViewModel } from '../CommandRunViewModel';
import { progressionText } from '../progressionText';
import { gearText, GearText } from './gearText';
import { gearNoteText } from './gearNoteText';
import { gearTargetText } from './Targets/gearTargetText';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { gearReasons } from './gearReasons';
import { GearHistoryView } from './ReadingHistory/GearHistoryView';
import { gearHistoryText } from './ReadingHistory/gearHistoryText';
import '../../Design/LabeledField.css';
import { FormAction, FormRow } from '../../Design/FormRow';
import './Gear.css';

type Upgrades = NonNullable<ReturnType<typeof UpgradesForCharacter.use>[0]['data']>;
type Slot = Upgrades['slots'][number];
type Candidate = Slot['candidates'][number];

type Num = (value: number, fractionDigits?: number) => string;

const score = (value: number | undefined | null, num: Num): string => value == null ? '—' : num(Number(value), 1);
const signed = (value: number | undefined | null, num: Num, unknown: string): string => value == null ? unknown : `${Number(value) > 0 ? '+' : ''}${num(Number(value), 1)}`;
const percent = (value: number | undefined | null, num: Num, text: GearText['tab']): string => value == null ? '' : fillTemplate(text.ofSlot, { percent: num(Number(value) * 100, 1) });
const statName = (stat: unknown, names: GearText['stats']): string => names[String(stat) as keyof GearText['stats']] ?? String(stat);
const statLine = (values: { stat: unknown; value: number }[], names: GearText['stats'], withSign = false): string =>
    values.length === 0 ? '—' : values.map(v => `${withSign && Number(v.value) > 0 ? '+' : ''}${v.value} ${statName(v.stat, names)}`).join(', ');

const PathsDrawer = ({ candidate, onClose }: { candidate?: Candidate; onClose: () => void }) => {
    const { paths, common } = useTranslation(gearText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const { locale, number, fill } = useMessageFormat();
    const acquisitionNote = useTranslatedNote(acquisitionNoteText, acquisitionValueKinds, { number: value => number(Number(value)) });
    return (
    <Dialog title={candidate?.name ?? ''} placement='end' width='min(460px, 100vw)' visible={!!candidate}
        buttons={null} dismissable initialFocus={DialogInitialFocus.Content} closeAriaLabel={common.close} onClose={() => onClose()}>
        {candidate && (
            <div className='gear-stack gear-stack--roomy'>
                <p className='gear-text gear-muted'>
                    {fillTemplate(paths.provenance, { bind: label(labels.bindRules, candidate.bind, shared.unknown), source: candidate.provenance.source, build: String(candidate.provenance.gameBuild), license: candidate.provenance.licenseLabel })}
                </p>
                {candidate.heldByCharacter && <div><Tag severity='success' value={paths.held} /></div>}
                {candidate.sourceUnknown && <p className='gear-text gear-muted'>{paths.sourceUnknown}</p>}
                {candidate.paths.map(path => (
                    <div key={path.pathKey} className='gear-stack gear-stack--tight gear-section--ruled'>
                        <div className='gear-row'>
                            <h3 className='gear-heading'>{label(labels.acquisitionKinds, path.kind, shared.unknown)}</h3>
                            <Tag severity='secondary' value={label(labels.evidenceLabels, path.evidence, shared.unknown)} />
                            {path.blocked && <Tag severity='danger' value={paths.blocked} />}
                        </div>
                        <p className='gear-text'>{path.description}</p>
                        {Number(path.kind) === 0 && (
                            <p className='gear-text'>
                                {path.dropChance != null
                                    ? fill(paths.chance, { percent: number(Number(path.dropChance) * 100, 1), samples: path.sampleCount ?? paths.samplesUnknown, confidence: label(labels.confidences, path.chanceConfidence, shared.unknown).toLowerCase(), attempts: path.expectedAttempts ?? '' })
                                    : paths.chanceUnknown}
                                {path.attemptsPerWeek != null ? fill(paths.perWeek, { count: path.attemptsPerWeek }) : ''}
                            </p>
                        )}
                        <p className='gear-text'>{fillTemplate(paths.cost, { time: minutesRange(path.minutesLow, path.minutesHigh, shared, locale), cost: copperOrUnknown(path.costCopper, shared.unknown, locale) })}{path.affordable === false ? paths.unaffordable : ''}</p>
                        {path.prerequisites.map(p => (
                            <div key={p.key} className='gear-row'>
                                <Tag severity={stateSeverity(p.state, 1, 2)} value={label(labels.prerequisiteStates, p.state, shared.unknown)} />
                                <span>{fillTemplate(paths.prerequisite, { label: acquisitionNote(p.label), detail: acquisitionNote(p.detail) })}</span>
                            </div>
                        ))}
                        {path.notes.map(note => <span key={note.key} className='gear-muted gear-caption'>{acquisitionNote(note)}</span>)}
                        {path.missingEvidence.map(missing => <span key={missing.key} className='gear-warning gear-caption'>{acquisitionNote(missing)}</span>)}
                    </div>
                ))}
                {candidate.ownedByAlts.length > 0 && (
                    <div className='gear-stack gear-stack--tight gear-section--ruled'>
                        <h3 className='gear-heading'>{paths.heldByOthers}</h3>
                        {candidate.ownedByAlts.map(owned => (
                            <p key={`${owned.characterId}-${owned.where}`} className='gear-text'>
                                {fillTemplate(paths.heldBy, { name: String(owned.name), where: owned.where, transfer: label(labels.transferStates, owned.transfer, shared.unknown), note: acquisitionNote(owned.note) })}
                            </p>
                        ))}
                    </div>
                )}
                <Button variant='ghost' onClick={onClose}>{common.close}</Button>
            </div>
        )}
    </Dialog>
    );
};

interface BuildSelectorProps {
    characterId: Guid;
    workspaceId: Guid;
    current?: Upgrades['weights'];
    onChanged: () => void;
    choice: boolean | undefined;
    onChoose: (open: boolean) => void;
}

const BuildSelector = withViewModel<CommandRunViewModel, BuildSelectorProps>(CommandRunViewModel, ({ viewModel, props: { characterId, workspaceId, current, onChanged, choice, onChoose } }) => {
    const [catalog] = ActiveCatalog.use();
    const [custom] = WeightSetsInWorkspace.use({ workspaceId });
    const [select] = SelectTargetBuild.use();
    const { build, tab } = useTranslation(gearText);
    const labels = useProgressionLabels();
    const { run, error, busy } = useRunner(viewModel, onChanged);
    const savedRole = current ? Number(current.role) : 2;
    const savedStage = current?.stage ?? 'Leveling';
    const savedWeightSet = current?.key ?? '';
    const [role, setRole] = useState(savedRole);
    const [stage, setStage] = useState(savedStage);
    const [weightSet, setWeightSet] = useState(savedWeightSet);
    const [weightSign, setWeightSign] = useState<SectionSign>();
    const options = [
        ...(catalog.data?.weightSets ?? []).map(set => ({ key: set.key, name: fillTemplate(build.fixtureSet, { name: set.name, version: set.version }), version: set.version })),
        ...custom.data.map(set => ({ key: set.id.toString(), name: fillTemplate(build.customSet, { name: set.name, source: set.sourceLabel, version: set.version }), version: set.version })),
    ];
    const chosen = options.find(option => option.key === weightSet);
    const roleOptions = labels.gearRoles.map((name, index) => ({ value: index, label: name }));
    const roleId = useId();
    const stageId = useId();
    const weightSetId = useId();

    const unsaved = isUnsavedDraft([role, stage, weightSet], [[savedRole, savedStage, savedWeightSet]]);
    const sign = error || weightSign === 'problem' ? 'problem' : unsaved || weightSign === 'unsaved' ? 'unsaved' : undefined;

    const submit = () => {
        if (!chosen) return;
        select.characterId = characterId as never;
        select.role = role as never;
        select.stage = stage;
        select.weightSetKey = chosen.key;
        select.weightSetVersion = chosen.version;
        run(select);
    };

    return (
        <FoldedSection title={<>{build.formTitle}{!current && <> · {tab.noBuildShort}</>}</>} titleId='gear-target-build'
            level='h3' choice={choice} onChoose={onChoose} sign={sign}>
            {!current && <p className='gear-text gear-muted'>{tab.noBuild}</p>}
            <FormRow columnWidth='260px'>
                <div className='labeled-field'>
                    <label id={`${roleId}-label`} htmlFor={roleId}>{build.role}</label>
                    <Dropdown id={roleId} aria-labelledby={`${roleId}-label`} options={roleOptions} optionValue='value' optionLabel='label' value={role}
                        onChange={next => { if (next != null) setRole(Number(next)); }} />
                </div>
                <div className='labeled-field'>
                    <label htmlFor={stageId}>{build.stage}</label>
                    <TextInput id={stageId} value={stage} onChange={setStage} maxLength={60} />
                </div>
                <div className='labeled-field'>
                    <label id={`${weightSetId}-label`} htmlFor={weightSetId}>{build.weightSet}</label>
                    <Dropdown id={weightSetId} aria-labelledby={`${weightSetId}-label`} options={options} optionValue='key' optionLabel='name' value={chosen ? weightSet : undefined}
                        onChange={next => { if (next != null) setWeightSet(String(next)); }} />
                </div>
                <FormAction><Button onClick={submit} disabled={busy || !chosen || !stage.trim()}>{build.select}</Button></FormAction>
            </FormRow>
            <RunError error={error} />
            <details className='gear-fold'>
                <summary>{tab.enterWeights}<SectionSignTag sign={weightSign} /></summary>
                <WeightEditor workspaceId={workspaceId} onSignChange={setWeightSign} />
            </details>
        </FoldedSection>
    );
});

const WeightEditor = withViewModel<CommandRunViewModel, { workspaceId: Guid; onSignChange: (sign: SectionSign) => void }>(CommandRunViewModel, ({ viewModel, props: { workspaceId, onSignChange } }) => {
    const [catalog] = ActiveCatalog.use();
    const { weights: text, stats: names } = useTranslation(gearText);
    const [save] = SaveCustomStatWeights.use();
    const nameId = useId();
    const [name, setName] = useState('');
    const [values, setValues] = useState<Record<string, number | null>>({});
    const done = useCallback(() => { setName(''); setValues({}); }, []);
    const { run, error, busy } = useRunner(viewModel, done);
    const hasDraft = name !== '' || Object.values(values).some(value => value != null);
    const sign = error ? 'problem' : hasDraft ? 'unsaved' : undefined;
    useEffect(() => onSignChange(sign), [onSignChange, sign]);
    const statKeys = (catalog.data?.stats ?? []).map(String);
    const weights = statKeys.map(stat => ({ stat, value: values[stat] })).filter((w): w is { stat: string; value: number } => w.value != null && Number.isFinite(w.value));

    const submit = () => {
        save.workspaceId = workspaceId as never;
        save.name = name;
        save.weights = weights as never;
        save.sourceLabel = 'Entered manually';
        run(save);
    };

    return (
        <div className='gear-stack'>
            <p className='gear-text gear-muted'>{text.intro}</p>
            <div className='gear-row gear-row--fields'>
                <div className='gear-field gear-field--auto'>
                    <label htmlFor={nameId}>{text.name}</label>
                    <TextInput id={nameId} value={name} onChange={setName} maxLength={80} />
                </div>
                {statKeys.map(stat => (
                    <div key={stat} className='gear-field gear-field--stat'>
                        <label htmlFor={`${nameId}-${stat}`}>{statName(stat, names)}</label>
                        <NumberInput id={`${nameId}-${stat}`} value={values[stat] ?? null} onChange={next => setValues(previous => ({ ...previous, [stat]: next }))} maximumFractionDigits={20} />
                    </div>
                ))}
                <Button variant='ghost' onClick={submit} disabled={busy || !name.trim() || weights.length === 0}>{text.save}</Button>
            </div>
            <RunError error={error} />
        </div>
    );
});

type GearTabProps = { characterId: Guid; workspaceId: Guid };

export function GearTab(props: GearTabProps) {
    const text = useTranslation(gearHistoryText);
    const [view, setView] = useState('overview');
    return <Tabs aria-label={text.views} value={view} onChange={setView} tabs={[
        { id: 'overview', label: text.overview, content: <GearOverview {...props} /> },
        { id: 'history', label: text.history, content: view === 'history' ? <GearHistoryView {...props} /> : null },
    ]} />;
}

/** Slots, build selector, weights and the upgrade table of one character. */
const GearOverview = withViewModel<CommandRunViewModel, GearTabProps>(CommandRunViewModel, ({ viewModel, props: { characterId, workspaceId } }) => {
    useScrollToAnchor();
    const phone = useBreakpointDown('sm');
    const [catalogChoice, setCatalogChoice] = useState<boolean>();
    const { common, tab, stats: names } = useTranslation(gearText);
    const { slots } = useTranslation(gearTargetText);
    const { common: shared } = useTranslation(progressionText);
    const noteCatalog = useTranslation(gearNoteText);
    const note = (value: ServerNote) => translateNote(value, noteCatalog);
    const labels = useProgressionLabels();
    const { locale, number } = useMessageFormat();
    const [result, perform] = UpgradesForCharacter.use({ characterId });
    const refresh = useCallback(() => { perform({ characterId }); }, [perform, characterId]);
    // A read right after a command can be older than the change, so read again when the live plan has changed.
    const [plan] = GearPlanForCharacter.use({ characterId });
    useRefreshOn(plan.isReady ? JSON.stringify(plan.data) : undefined, refresh);
    const [setGoal] = SetGearUpgradeGoal.use();
    const [closeGoal] = CloseGearUpgradeGoal.use();
    const { run, error, busy } = useRunner(viewModel, refresh);
    const [open, setOpen] = useState<Candidate>();
    // Both are held above QueryState, so a refresh keeps what the user opened.
    const [buildChoice, setBuildChoice] = useState<boolean>();
    const [expandedSlots, setExpandedSlots] = useState<ReadonlySet<number>>(new Set());
    const toggleSlot = (slot: number) => setExpandedSlots(previous => {
        const next = new Set(previous);
        if (!next.delete(slot)) next.add(slot);
        return next;
    });
    const data = result.isReady && result.hasData ? result.data : undefined;
    // Without weights nothing is scored; the target build panel says so once.
    const scored = !!data?.weights;

    const goalFor = (slot: Slot, candidate: Candidate) => {
        setGoal.workspaceId = workspaceId;
        setGoal.characterId = characterId as never;
        setGoal.slot = slot.slot;
        setGoal.item = candidate.item as never;
        setGoal.pathKey = candidate.paths.find(path => !path.blocked)?.pathKey ?? candidate.paths[0]?.pathKey as never;
        run(setGoal);
    };
    const close = (slot: Slot, reason: number) => {
        closeGoal.workspaceId = workspaceId;
        closeGoal.characterId = characterId as never;
        closeGoal.slot = slot.slot;
        closeGoal.reason = reason as never;
        run(closeGoal);
    };

    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage={tab.notFound}>
            {data && (
                <div className='gear-stack gear-stack--roomy'>
                    <div className='gear-stack gear-stack--tight'>
                        <FoldedSection title={<>
                            {fillTemplate(shared.catalogVersion, { version: data.catalog.version, build: String(data.catalog.gameBuild) })}
                            {data.catalog.isFixture && <> · {tab.testCatalog}</>}
                        </>} titleId='gear-catalog' level='h2' choice={catalogChoice} onChoose={setCatalogChoice}>
                            <CatalogNotice catalog={{ ...data.catalog, note: note(data.catalogNote) }} />
                        </FoldedSection>
                        <Notes title={tab.blocking} items={data.blocking.map(note)} severity='warning' />
                    </div>
                    <Panel title={tab.targetBuild} action={<DemoChip isDemo={data.isDemo} />}>
                        {data.weights ? (
                            <p className='gear-text'>
                                {fillTemplate(tab.buildLine, { role: label(labels.gearRoles, data.weights.role, shared.unknown), stage: data.weights.stage, name: data.weights.name, version: data.weights.version, source: data.weights.sourceLabel, build: String(data.weights.gameBuild) })}
                                {' '}{fillTemplate(tab.weightsLine, { weights: statLine(data.weights.weights, names) })}
                            </p>
                        ) : null}
                        <BuildSelector key={data.weights?.key ?? 'none'} characterId={characterId} workspaceId={workspaceId} current={data.weights} onChanged={refresh}
                            choice={buildChoice} onChoose={setBuildChoice} />
                    </Panel>
                    <Panel title={tab.slotsTitle} action={
                        <div className='gear-row'>
                            <span className='gear-muted'>{fillTemplate(tab.observed, { when: data.equipmentObservedAt ? formatRelative(data.equipmentObservedAt, undefined, locale) : tab.never })}</span>
                            <CompletenessChip completeness={data.equipmentCompleteness} />
                        </div>
                    }>
                        <RunError error={error} />
                        <NativeCardTable layout='brief' aria-label={tab.tableLabel} className='gear-slot-table'>
                            <thead>
                                <tr>{[tab.columns.slot, tab.columns.item, tab.columns.stats, ...(scored ? [tab.columns.score, tab.columns.change] : []), tab.columns.assessment, tab.columns.sources, '', ...(phone ? [''] : [])].map((h, i) => <th key={i} scope='col'>{h}</th>)}</tr>
                            </thead>
                            <tbody>
                                {data.slots.flatMap(slot => {
                                    const slotName = slots[slot.slot as keyof typeof slots] ?? slot.slotName;
                                    const others = slot.candidates.filter((candidate, index) => index > 0 && !candidate.isGoal);
                                    const expanded = expandedSlots.has(Number(slot.slot));
                                    const equipment = slot.equipped ? slot.equipped.name : Number(data.equipmentCompleteness) === 2 ? tab.empty : tab.notObserved;
                                    const equipmentStats = slot.equipped ? statLine(slot.equipped.stats, names) : '—';
                                    return [
                                        <tr key={`slot-${slot.slot}`} className='gear-slot-row'>
                                            <th scope='row'><strong>{slotName}</strong>{phone && <> · {equipment}{slot.equipped && ` (${tab.worn})`}</>}</th>
                                            <td>{!phone && equipment}</td>
                                            <td>{!phone && equipmentStats}</td>
                                            {scored && <td>{!phone && score(slot.currentScore, number)}</td>}
                                            {scored && <td>{!phone && slot.equipped ? tab.worn : null}</td>}
                                            <td>{!phone && !scored && slot.equipped ? tab.worn : null}</td>
                                            <td />
                                            <td>
                                                {slot.goalItem != null && (
                                                    <div className='gear-row gear-row--actions'>
                                                        <Button variant='ghost' size='small' disabled={busy} onClick={() => close(slot, 0)}>{tab.goalAcquired}</Button>
                                                        <Button variant='ghost' size='small' disabled={busy} onClick={() => close(slot, 1)}>{tab.abandonGoal}</Button>
                                                    </div>
                                                )}
                                            </td>
                                            {phone && <td className='gear-row-details'>{(slot.equipped || slot.currentScore != null) && <details>
                                                <summary>{tab.details}</summary>
                                                <div>{tab.columns.stats}: {equipmentStats}</div>
                                                {scored && <div>{tab.columns.score}: {score(slot.currentScore, number)}</div>}
                                            </details>}</td>}
                                        </tr>,
                                        ...slot.candidates.filter(candidate => expanded || !others.includes(candidate)).map(candidate => {
                                            const assessment = scored && <Tag severity={candidate.recommended ? 'success' : 'secondary'} value={label(labels.upgradeBuckets, candidate.bucket, shared.unknown)} />;
                                            const reasons = gearReasons(candidate.notRecommendedReasons, scored);
                                            const stats = <>{statLine(candidate.stats, names)}
                                                {candidate.statDeltas.length > 0 && <div className='gear-muted gear-caption'>{statLine(candidate.statDeltas, names, true)}</div>}
                                            </>;
                                            const change = <>{signed(candidate.delta, number, common.unknown)}{percent(candidate.significance, number, tab)}</>;
                                            const sources = <>{candidate.sourceUnknown ? tab.sourceUnknown : candidate.paths.map(path => label(labels.acquisitionKinds, path.kind, shared.unknown)).join(', ')}
                                                {candidate.ownedByAlts.length > 0 && <div className='gear-muted gear-caption'>{fillTemplate(tab.heldBy, { names: candidate.ownedByAlts.map(o => String(o.name)).join(', ') })}</div>}
                                            </>;
                                            return <tr key={`slot-${slot.slot}-${candidate.item}`} className='gear-candidate-row'>
                                                <td />
                                                <td>
                                                    {candidate.name}
                                                    {candidate.isGoal && <span className='gear-tag'><Tag severity='info' value={tab.goal} /></span>}
                                                    {candidate.heldByCharacter && <span className='gear-tag'><Tag severity='success' value={tab.heldChip} /></span>}
                                                    {phone && assessment && <span className='gear-tag'>{assessment}</span>}
                                                    {phone && reasons.length > 0 && <span className='gear-tag'><Tag severity='warn' value={tab.blocking} /></span>}
                                                </td>
                                                <td>{!phone && stats}</td>
                                                {scored && <td>{!phone && score(candidate.score, number)}</td>}
                                                {scored && <td>{!phone && change}</td>}
                                                <td>
                                                    {!phone && assessment}
                                                    {!phone && reasons.map(reason => <div key={reason.key} className='gear-muted gear-caption'>{note(reason)}</div>)}
                                                </td>
                                                <td>{!phone && sources}</td>
                                                <td>
                                                    <div className='gear-row gear-row--actions'>
                                                        <Button variant='ghost' size='small' onClick={() => setOpen(candidate)}>{tab.acquisition}</Button>
                                                        {!candidate.isGoal && <Button variant='ghost' size='small' disabled={busy} onClick={() => goalFor(slot, candidate)}>{tab.setGoal}</Button>}
                                                    </div>
                                                </td>
                                                {phone && <td className='gear-row-details'>
                                                    <details>
                                                        <summary>{tab.details}</summary>
                                                        <div>{tab.columns.stats}: {stats}</div>
                                                        {scored && <div>{tab.columns.score}: {score(candidate.score, number)} · {tab.columns.change}: {change}</div>}
                                                        {reasons.map(reason => <div key={reason.key}>{note(reason)}</div>)}
                                                        <div>{tab.columns.sources}: {sources}</div>
                                                    </details>
                                                </td>}
                                            </tr>;
                                        }),
                                        ...(others.length === 0 ? [] : [
                                            <tr key={`more-${slot.slot}`} className='gear-slot-more'>
                                                <td colSpan={(scored ? 8 : 6) + (phone ? 1 : 0)}>
                                                    <Button variant='ghost' size='small' aria-expanded={expanded} onClick={() => toggleSlot(Number(slot.slot))}
                                                        label={fillTemplate(expanded ? tab.showFewer : tab.showMore, { count: others.length, slot: slotName })} />
                                                </td>
                                            </tr>,
                                        ]),
                                    ];
                                })}
                            </tbody>
                        </NativeCardTable>
                    </Panel>
                    {data.notModeled.length > 0 && (
                        <details className='gear-fold'>
                            <summary>{tab.notModeled}</summary>
                            <ul className='gear-list'>{data.notModeled.map(note).map(item => <li key={item}>{item}</li>)}</ul>
                        </details>
                    )}
                    <PathsDrawer candidate={open} onClose={() => setOpen(undefined)} />
                </div>
            )}
        </QueryState>
    );
});
