// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Chip, Drawer, MenuItem, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { fillTemplate } from '../../Localization/fillTemplate';
import { UpgradesForCharacter } from './Upgrades/Upgrades';
import { SelectTargetBuild } from './BuildSelection/BuildSelection';
import { SetGearUpgradeGoal } from './GoalSetting/GoalSetting';
import { CloseGearUpgradeGoal } from './GoalClosing/GoalClosing';
import { SaveCustomStatWeights, WeightSetsInWorkspace } from './WeightSets/WeightSets';
import { ActiveCatalog } from '../Catalog/Versions/Versions';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import {
    CatalogNotice, DemoChip, Notes, Panel, RunError, copperOrUnknown, label, minutesRange, stateColor, useProgressionLabels, useRun,
} from '../progressionShared';
import { progressionText } from '../progressionText';
import { gearText, GearText } from './gearText';
import { scrollTableSx } from '../../Design/responsive';
import { stackedFormSx } from '../../Design/responsive';

type Upgrades = NonNullable<ReturnType<typeof UpgradesForCharacter.use>[0]['data']>;
type Slot = Upgrades['slots'][number];
type Candidate = Slot['candidates'][number];

type Num = (value: number, fractionDigits?: number) => string;

const score = (value: number | undefined | null, num: Num): string => value == null ? '—' : num(Number(value), 1);
const signed = (value: number | undefined | null, num: Num, unknown: string): string => value == null ? unknown : `${Number(value) > 0 ? '+' : ''}${num(Number(value), 1)}`;
const percent = (value: number | undefined | null, num: Num, text: GearText['tab']): string => value == null ? '' : fillTemplate(text.ofSlot, { percent: num(Number(value) * 100, 1) });
const stats = (values: { stat: unknown; value: number }[], withSign = false): string =>
    values.length === 0 ? '—' : values.map(v => `${withSign && Number(v.value) > 0 ? '+' : ''}${v.value} ${String(v.stat)}`).join(', ');

const PathsDrawer = ({ candidate, onClose }: { candidate?: Candidate; onClose: () => void }) => {
    const { paths, common } = useTranslation(gearText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const { number } = useMessageFormat();
    return (
    <Drawer anchor='right' open={!!candidate} onClose={onClose}>
        {candidate && (
            <Box sx={{ width: { xs: '100vw', sm: 460 }, p: 2, display: 'flex', flexDirection: 'column', gap: 2 }} role='dialog' aria-label={fillTemplate(paths.acquisitionOf, { name: candidate.name })}>
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <Typography variant='h6' component='h2'>{candidate.name}</Typography>
                    <Button onClick={onClose}>{common.close}</Button>
                </Box>
                <Typography variant='body2' color='text.secondary'>
                    {fillTemplate(paths.provenance, { bind: label(labels.bindRules, candidate.bind, shared.unknown), source: candidate.provenance.source, build: String(candidate.provenance.gameBuild), license: candidate.provenance.licenseLabel })}
                </Typography>
                {candidate.heldByCharacter && <Chip size='small' color='success' label={paths.held} sx={{ alignSelf: 'flex-start' }} />}
                {candidate.sourceUnknown && <Typography color='text.secondary'>{paths.sourceUnknown}</Typography>}
                {candidate.paths.map(path => (
                    <Box key={path.pathKey} sx={{ borderTop: 1, borderColor: 'divider', pt: 1.5, display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                            <Typography variant='subtitle2'>{label(labels.acquisitionKinds, path.kind, shared.unknown)}</Typography>
                            <Chip size='small' variant='outlined' label={label(labels.evidenceLabels, path.evidence, shared.unknown)} />
                            {path.blocked && <Chip size='small' color='error' label={paths.blocked} />}
                        </Box>
                        <Typography variant='body2'>{path.description}</Typography>
                        {Number(path.kind) === 0 && (
                            <Typography variant='body2'>
                                {path.dropChance != null
                                    ? fillTemplate(paths.chance, { percent: number(Number(path.dropChance) * 100, 1), samples: path.sampleCount ?? paths.samplesUnknown, confidence: label(labels.confidences, path.chanceConfidence, shared.unknown).toLowerCase(), attempts: path.expectedAttempts ?? '' })
                                    : paths.chanceUnknown}
                                {path.attemptsPerWeek != null ? fillTemplate(paths.perWeek, { count: path.attemptsPerWeek }) : ''}
                            </Typography>
                        )}
                        <Typography variant='body2'>{fillTemplate(paths.cost, { time: minutesRange(path.minutesLow, path.minutesHigh, shared), cost: copperOrUnknown(path.costCopper, shared.unknown) })}{path.affordable === false ? paths.unaffordable : ''}</Typography>
                        {path.prerequisites.map(p => (
                            <Box key={p.key} sx={{ display: 'flex', gap: 1, alignItems: 'baseline' }}>
                                <Chip size='small' color={stateColor(p.state, 1, 2)} variant={Number(p.state) === 0 ? 'outlined' : 'filled'} label={label(labels.prerequisiteStates, p.state, shared.unknown)} />
                                <Typography variant='body2'>{fillTemplate(paths.prerequisite, { label: p.label, detail: p.detail })}</Typography>
                            </Box>
                        ))}
                        {path.notes.map(note => <Typography key={note} variant='caption' color='text.secondary'>{note}</Typography>)}
                        {path.missingEvidence.map(missing => <Typography key={missing} variant='caption' color='warning.main'>{missing}</Typography>)}
                    </Box>
                ))}
                {candidate.ownedByAlts.length > 0 && (
                    <Box sx={{ borderTop: 1, borderColor: 'divider', pt: 1.5 }}>
                        <Typography variant='subtitle2'>{paths.heldByOthers}</Typography>
                        {candidate.ownedByAlts.map(owned => (
                            <Typography key={`${owned.characterId}-${owned.where}`} variant='body2'>
                                {fillTemplate(paths.heldBy, { name: String(owned.name), where: owned.where, transfer: label(labels.transferStates, owned.transfer, shared.unknown), note: owned.note })}
                            </Typography>
                        ))}
                    </Box>
                )}
            </Box>
        )}
    </Drawer>
    );
};

const BuildSelector = ({ characterId, workspaceId, current, onChanged }: { characterId: Guid; workspaceId: Guid; current?: Upgrades['weights']; onChanged: () => void }) => {
    const [catalog] = ActiveCatalog.use();
    const [custom] = WeightSetsInWorkspace.use({ workspaceId });
    const [select] = SelectTargetBuild.use();
    const { build } = useTranslation(gearText);
    const labels = useProgressionLabels();
    const { run, error, busy } = useRun(onChanged);
    const [role, setRole] = useState<number>(current ? Number(current.role) : 2);
    const [stage, setStage] = useState(current?.stage ?? 'Leveling');
    const [weightSet, setWeightSet] = useState(current?.key ?? '');
    const options = [
        ...(catalog.data?.weightSets ?? []).map(set => ({ key: set.key, name: fillTemplate(build.fixtureSet, { name: set.name, version: set.version }), version: set.version })),
        ...custom.data.map(set => ({ key: set.id.toString(), name: fillTemplate(build.customSet, { name: set.name, source: set.sourceLabel, version: set.version }), version: set.version })),
    ];
    const chosen = options.find(option => option.key === weightSet);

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
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx }}>
                <TextField select size='small' label={build.role} value={role} onChange={e => setRole(Number(e.target.value))} sx={{ minWidth: 130 }}>
                    {labels.gearRoles.map((name, index) => <MenuItem key={name} value={index}>{name}</MenuItem>)}
                </TextField>
                <TextField size='small' label={build.stage} value={stage} onChange={e => setStage(e.target.value)} slotProps={{ htmlInput: { maxLength: 60 } }} />
                <TextField select size='small' label={build.weightSet} value={chosen ? weightSet : ''} onChange={e => setWeightSet(e.target.value)} sx={{ minWidth: 260 }}>
                    {options.map(option => <MenuItem key={option.key} value={option.key}>{option.name}</MenuItem>)}
                </TextField>
                <Button variant='contained' onClick={submit} disabled={busy || !chosen || !stage.trim()}>{build.select}</Button>
            </Box>
            <RunError error={error} />
        </Box>
    );
};

const WeightEditor = ({ workspaceId }: { workspaceId: Guid }) => {
    const [catalog] = ActiveCatalog.use();
    const { weights: text } = useTranslation(gearText);
    const [save] = SaveCustomStatWeights.use();
    const [name, setName] = useState('');
    const [values, setValues] = useState<Record<string, string>>({});
    const done = useCallback(() => { setName(''); setValues({}); }, []);
    const { run, error, busy } = useRun(done);
    const statKeys = (catalog.data?.stats ?? []).map(String);
    const weights = statKeys.map(stat => ({ stat, value: Number(values[stat]) })).filter(w => values[w.stat]?.trim() && Number.isFinite(w.value));

    const submit = () => {
        save.workspaceId = workspaceId as never;
        save.name = name;
        save.weights = weights as never;
        save.sourceLabel = 'Entered manually';
        run(save);
    };

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <TextField size='small' label={text.name} value={name} onChange={e => setName(e.target.value)} slotProps={{ htmlInput: { maxLength: 80 } }} />
                {statKeys.map(stat => (
                    <TextField key={stat} size='small' type='number' label={stat} value={values[stat] ?? ''} onChange={e => setValues(previous => ({ ...previous, [stat]: e.target.value }))} sx={{ width: 120 }} />
                ))}
                <Button onClick={submit} disabled={busy || !name.trim() || weights.length === 0}>{text.save}</Button>
            </Box>
            <RunError error={error} />
        </Box>
    );
};

/** Slots, build selector, weights and the upgrade table of one character. */
export const GearTab = ({ characterId, workspaceId }: { characterId: Guid; workspaceId: Guid }) => {
    const { common, tab } = useTranslation(gearText);
    const { common: shared } = useTranslation(progressionText);
    const labels = useProgressionLabels();
    const { number } = useMessageFormat();
    const [result, perform] = UpgradesForCharacter.use({ characterId });
    const refresh = useCallback(() => { perform({ characterId }); }, [perform, characterId]);
    const [setGoal] = SetGearUpgradeGoal.use();
    const [closeGoal] = CloseGearUpgradeGoal.use();
    const { run, error, busy } = useRun(refresh);
    const [open, setOpen] = useState<Candidate>();
    const data = result.data;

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
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage={tab.notFound}>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <CatalogNotice catalog={data.catalog} />
                    <Notes title={tab.blocking} items={data.blocking} severity='warning' />
                    <Panel title={tab.targetBuild} action={<DemoChip isDemo={data.isDemo} />}>
                        {data.weights ? (
                            <Typography variant='body2'>
                                {fillTemplate(tab.buildLine, { role: label(labels.gearRoles, data.weights.role, shared.unknown), stage: data.weights.stage, name: data.weights.name, version: data.weights.version, source: data.weights.sourceLabel, build: String(data.weights.gameBuild) })}
                                {' '}{fillTemplate(tab.weightsLine, { weights: stats(data.weights.weights) })}
                            </Typography>
                        ) : <Typography color='text.secondary'>{tab.noBuild}</Typography>}
                        <BuildSelector key={data.weights?.key ?? 'none'} characterId={characterId} workspaceId={workspaceId} current={data.weights} onChanged={refresh} />
                        <WeightEditor workspaceId={workspaceId} />
                    </Panel>
                    <Panel title={tab.slotsTitle} action={
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                            <Typography variant='body2' color='text.secondary'>{fillTemplate(tab.observed, { when: data.equipmentObservedAt ? formatRelative(data.equipmentObservedAt) : tab.never })}</Typography>
                            <CompletenessChip completeness={data.equipmentCompleteness} />
                        </Box>
                    }>
                        <RunError error={error} />
                        <TableContainer>
                            <Table size='small' aria-label={tab.tableLabel} sx={scrollTableSx}>
                                <TableHead>
                                    <TableRow>{[tab.columns.slot, tab.columns.item, tab.columns.stats, tab.columns.score, tab.columns.change, tab.columns.assessment, tab.columns.sources, ''].map((h, i) => <TableCell key={i}>{h}</TableCell>)}</TableRow>
                                </TableHead>
                                <TableBody>
                                    {data.slots.flatMap(slot => [
                                        <TableRow key={`slot-${slot.slot}`} sx={{ bgcolor: 'action.hover' }}>
                                            <TableCell component='th' scope='row'><strong>{slot.slotName}</strong></TableCell>
                                            <TableCell>{slot.equipped ? slot.equipped.name : Number(data.equipmentCompleteness) === 2 ? tab.empty : tab.notObserved}</TableCell>
                                            <TableCell>{slot.equipped ? stats(slot.equipped.stats) : '—'}</TableCell>
                                            <TableCell>{score(slot.currentScore, number)}</TableCell>
                                            <TableCell>{tab.worn}</TableCell>
                                            <TableCell />
                                            <TableCell />
                                            <TableCell>
                                                {slot.goalItem != null && (
                                                    <Box sx={{ display: 'flex', gap: 0.5 }}>
                                                        <Button size='small' disabled={busy} onClick={() => close(slot, 0)}>{tab.goalAcquired}</Button>
                                                        <Button size='small' disabled={busy} onClick={() => close(slot, 1)}>{tab.abandonGoal}</Button>
                                                    </Box>
                                                )}
                                            </TableCell>
                                        </TableRow>,
                                        ...slot.candidates.map(candidate => (
                                            <TableRow key={`slot-${slot.slot}-${candidate.item}`}>
                                                <TableCell />
                                                <TableCell>
                                                    {candidate.name}
                                                    {candidate.isGoal && <Chip size='small' color='info' label={tab.goal} sx={{ ml: 1 }} />}
                                                    {candidate.heldByCharacter && <Chip size='small' color='success' variant='outlined' label={tab.heldChip} sx={{ ml: 1 }} />}
                                                </TableCell>
                                                <TableCell>
                                                    {stats(candidate.stats)}
                                                    {candidate.statDeltas.length > 0 && <Typography variant='caption' color='text.secondary' component='div'>{stats(candidate.statDeltas, true)}</Typography>}
                                                </TableCell>
                                                <TableCell>{score(candidate.score, number)}</TableCell>
                                                <TableCell>{signed(candidate.delta, number, common.unknown)}{percent(candidate.significance, number, tab)}</TableCell>
                                                <TableCell>
                                                    <Chip size='small' color={candidate.recommended ? 'success' : 'default'} variant={candidate.recommended ? 'filled' : 'outlined'} label={label(labels.upgradeBuckets, candidate.bucket, shared.unknown)} />
                                                    {candidate.notRecommendedReasons.map(reason => <Typography key={reason} variant='caption' color='text.secondary' component='div'>{reason}</Typography>)}
                                                </TableCell>
                                                <TableCell>
                                                    {candidate.sourceUnknown ? tab.sourceUnknown : candidate.paths.map(path => label(labels.acquisitionKinds, path.kind, shared.unknown)).join(', ')}
                                                    {candidate.ownedByAlts.length > 0 && <Typography variant='caption' color='text.secondary' component='div'>{fillTemplate(tab.heldBy, { names: candidate.ownedByAlts.map(o => String(o.name)).join(', ') })}</Typography>}
                                                </TableCell>
                                                <TableCell>
                                                    <Box sx={{ display: 'flex', gap: 0.5 }}>
                                                        <Button size='small' onClick={() => setOpen(candidate)}>{tab.acquisition}</Button>
                                                        {!candidate.isGoal && <Button size='small' disabled={busy} onClick={() => goalFor(slot, candidate)}>{tab.setGoal}</Button>}
                                                    </Box>
                                                </TableCell>
                                            </TableRow>
                                        )),
                                    ])}
                                </TableBody>
                            </Table>
                        </TableContainer>
                    </Panel>
                    <Notes title={tab.notModeled} items={data.notModeled} />
                    <PathsDrawer candidate={open} onClose={() => setOpen(undefined)} />
                </Box>
            )}
        </QueryState>
    );
};
