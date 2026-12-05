// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useState } from 'react';
import { Box, Button, Chip, Drawer, MenuItem, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { UpgradesForCharacter } from './Upgrades/Upgrades';
import { SelectTargetBuild } from './BuildSelection/BuildSelection';
import { SetGearUpgradeGoal } from './GoalSetting/GoalSetting';
import { CloseGearUpgradeGoal } from './GoalClosing/GoalClosing';
import { SaveCustomStatWeights, WeightSetsInWorkspace } from './WeightSets/WeightSets';
import { ActiveCatalog } from '../Catalog/Versions/Versions';
import { CompletenessChip } from '../../Design/CompletenessChip';
import { QueryState } from '../../Design/QueryState';
import { formatRelative } from '../../Design/format';
import {
    CatalogNotice, DemoChip, Notes, Panel, RunError, acquisitionKinds, bindRules, confidences, copperOrUnknown, evidenceLabels, gearRoles, label,
    minutesRange, prerequisiteStates, stateColor, transferStates, upgradeBuckets, useRun,
} from '../progressionShared';

type Upgrades = NonNullable<ReturnType<typeof UpgradesForCharacter.use>[0]['data']>;
type Slot = Upgrades['slots'][number];
type Candidate = Slot['candidates'][number];

const score = (value: number | undefined | null): string => value == null ? '—' : Number(value).toFixed(1);
const signed = (value: number | undefined | null): string => value == null ? 'Unknown' : `${Number(value) > 0 ? '+' : ''}${Number(value).toFixed(1)}`;
const percent = (value: number | undefined | null): string => value == null ? '' : ` (${(Number(value) * 100).toFixed(1)}% of slot)`;
const stats = (values: { stat: unknown; value: number }[], withSign = false): string =>
    values.length === 0 ? '—' : values.map(v => `${withSign && Number(v.value) > 0 ? '+' : ''}${v.value} ${String(v.stat)}`).join(', ');

const PathsDrawer = ({ candidate, onClose }: { candidate?: Candidate; onClose: () => void }) => (
    <Drawer anchor='right' open={!!candidate} onClose={onClose}>
        {candidate && (
            <Box sx={{ width: { xs: '100vw', sm: 460 }, p: 2, display: 'flex', flexDirection: 'column', gap: 2 }} role='dialog' aria-label={`Acquisition of ${candidate.name}`}>
                <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <Typography variant='h6' component='h2'>{candidate.name}</Typography>
                    <Button onClick={onClose}>Close</Button>
                </Box>
                <Typography variant='body2' color='text.secondary'>
                    {label(bindRules, candidate.bind)} · {candidate.provenance.source} · build {String(candidate.provenance.gameBuild)} · {candidate.provenance.licenseLabel}
                </Typography>
                {candidate.heldByCharacter && <Chip size='small' color='success' label='Observed in this character’s possession' sx={{ alignSelf: 'flex-start' }} />}
                {candidate.sourceUnknown && <Typography color='text.secondary'>Source unknown.</Typography>}
                {candidate.paths.map(path => (
                    <Box key={path.pathKey} sx={{ borderTop: 1, borderColor: 'divider', pt: 1.5, display: 'flex', flexDirection: 'column', gap: 0.5 }}>
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                            <Typography variant='subtitle2'>{label(acquisitionKinds, path.kind)}</Typography>
                            <Chip size='small' variant='outlined' label={label(evidenceLabels, path.evidence)} />
                            {path.blocked && <Chip size='small' color='error' label='Not open now' />}
                        </Box>
                        <Typography variant='body2'>{path.description}</Typography>
                        {Number(path.kind) === 0 && (
                            <Typography variant='body2'>
                                {path.dropChance != null
                                    ? `Chance ${(Number(path.dropChance) * 100).toFixed(1)}% from ${path.sampleCount ?? 'unknown'} samples (confidence ${label(confidences, path.chanceConfidence).toLowerCase()}); about ${path.expectedAttempts} attempts on average`
                                    : 'Chance unknown'}
                                {path.attemptsPerWeek != null ? `; at most ${path.attemptsPerWeek} per week` : ''}
                            </Typography>
                        )}
                        <Typography variant='body2'>{minutesRange(path.minutesLow, path.minutesHigh)} · Cost: {copperOrUnknown(path.costCopper)}{path.affordable === false ? ' (more than observed money)' : ''}</Typography>
                        {path.prerequisites.map(p => (
                            <Box key={p.key} sx={{ display: 'flex', gap: 1, alignItems: 'baseline' }}>
                                <Chip size='small' color={stateColor(p.state, 1, 2)} variant={Number(p.state) === 0 ? 'outlined' : 'filled'} label={label(prerequisiteStates, p.state)} />
                                <Typography variant='body2'>{p.label} — {p.detail}</Typography>
                            </Box>
                        ))}
                        {path.notes.map(note => <Typography key={note} variant='caption' color='text.secondary'>{note}</Typography>)}
                        {path.missingEvidence.map(missing => <Typography key={missing} variant='caption' color='warning.main'>{missing}</Typography>)}
                    </Box>
                ))}
                {candidate.ownedByAlts.length > 0 && (
                    <Box sx={{ borderTop: 1, borderColor: 'divider', pt: 1.5 }}>
                        <Typography variant='subtitle2'>Held by other characters</Typography>
                        {candidate.ownedByAlts.map(owned => (
                            <Typography key={`${owned.characterId}-${owned.where}`} variant='body2'>
                                {String(owned.name)} ({owned.where}): {label(transferStates, owned.transfer)}. {owned.note}
                            </Typography>
                        ))}
                    </Box>
                )}
            </Box>
        )}
    </Drawer>
);

const BuildSelector = ({ characterId, workspaceId, current, onChanged }: { characterId: Guid; workspaceId: Guid; current?: Upgrades['weights']; onChanged: () => void }) => {
    const [catalog] = ActiveCatalog.use();
    const [custom] = WeightSetsInWorkspace.use({ workspaceId });
    const [select] = SelectTargetBuild.use();
    const { run, error, busy } = useRun(onChanged);
    const [role, setRole] = useState<number>(current ? Number(current.role) : 2);
    const [stage, setStage] = useState(current?.stage ?? 'Leveling');
    const [weightSet, setWeightSet] = useState(current?.key ?? '');
    const options = [
        ...(catalog.data?.weightSets ?? []).map(set => ({ key: set.key, name: `${set.name} (fixture, v${set.version})`, version: set.version })),
        ...custom.data.map(set => ({ key: set.id.toString(), name: `${set.name} (${set.sourceLabel}, v${set.version})`, version: set.version })),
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
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                <TextField select size='small' label='Role' value={role} onChange={e => setRole(Number(e.target.value))} sx={{ minWidth: 130 }}>
                    {gearRoles.map((name, index) => <MenuItem key={name} value={index}>{name}</MenuItem>)}
                </TextField>
                <TextField size='small' label='Stage' value={stage} onChange={e => setStage(e.target.value)} slotProps={{ htmlInput: { maxLength: 60 } }} />
                <TextField select size='small' label='Weight set' value={chosen ? weightSet : ''} onChange={e => setWeightSet(e.target.value)} sx={{ minWidth: 260 }}>
                    {options.map(option => <MenuItem key={option.key} value={option.key}>{option.name}</MenuItem>)}
                </TextField>
                <Button variant='contained' onClick={submit} disabled={busy || !chosen || !stage.trim()}>Select build</Button>
            </Box>
            <RunError error={error} />
        </Box>
    );
};

const WeightEditor = ({ workspaceId }: { workspaceId: Guid }) => {
    const [catalog] = ActiveCatalog.use();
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
            <Typography variant='body2' color='text.secondary'>A custom weight set is your own data. Only the stats below are accepted, as plain numbers.</Typography>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <TextField size='small' label='Name' value={name} onChange={e => setName(e.target.value)} slotProps={{ htmlInput: { maxLength: 80 } }} />
                {statKeys.map(stat => (
                    <TextField key={stat} size='small' type='number' label={stat} value={values[stat] ?? ''} onChange={e => setValues(previous => ({ ...previous, [stat]: e.target.value }))} sx={{ width: 120 }} />
                ))}
                <Button onClick={submit} disabled={busy || !name.trim() || weights.length === 0}>Save weight set</Button>
            </Box>
            <RunError error={error} />
        </Box>
    );
};

/** Slots, build selector, weights and the upgrade table of one character. */
export const GearTab = ({ characterId, workspaceId }: { characterId: Guid; workspaceId: Guid }) => {
    const [result, perform] = UpgradesForCharacter.use({ characterId });
    const refresh = useCallback(() => { perform({ characterId }); }, [perform, characterId]);
    const [setGoal] = SetGearUpgradeGoal.use();
    const [closeGoal] = CloseGearUpgradeGoal.use();
    const { run, error, busy } = useRun(refresh);
    const [open, setOpen] = useState<Candidate>();
    const data = result.data;

    const goalFor = (slot: Slot, candidate: Candidate) => {
        setGoal.characterId = characterId as never;
        setGoal.slot = slot.slot;
        setGoal.item = candidate.item as never;
        setGoal.pathKey = candidate.paths.find(path => !path.blocked)?.pathKey ?? candidate.paths[0]?.pathKey as never;
        run(setGoal);
    };
    const close = (slot: Slot, reason: number) => {
        closeGoal.characterId = characterId as never;
        closeGoal.slot = slot.slot;
        closeGoal.reason = reason as never;
        run(closeGoal);
    };

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!data || !data.name} emptyMessage='Character not found.'>
            {data && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <CatalogNotice catalog={data.catalog} />
                    <Notes title='Unknown or blocking' items={data.blocking} severity='warning' />
                    <Panel title='Target build' action={<DemoChip isDemo={data.isDemo} />}>
                        {data.weights ? (
                            <Typography variant='body2'>
                                {label(gearRoles, data.weights.role)} · {data.weights.stage} · {data.weights.name} v{data.weights.version} ({data.weights.sourceLabel}; build {String(data.weights.gameBuild)}).
                                Weights: {stats(data.weights.weights)}
                            </Typography>
                        ) : <Typography color='text.secondary'>No target build selected. There are no universal weights; pick or enter a weight set.</Typography>}
                        <BuildSelector key={data.weights?.key ?? 'none'} characterId={characterId} workspaceId={workspaceId} current={data.weights} onChanged={refresh} />
                        <WeightEditor workspaceId={workspaceId} />
                    </Panel>
                    <Panel title='Slots and upgrades' action={
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                            <Typography variant='body2' color='text.secondary'>Equipment observed: {data.equipmentObservedAt ? formatRelative(data.equipmentObservedAt) : 'never'}</Typography>
                            <CompletenessChip completeness={data.equipmentCompleteness} />
                        </Box>
                    }>
                        <RunError error={error} />
                        <TableContainer>
                            <Table size='small' aria-label='Slots and upgrade candidates'>
                                <TableHead>
                                    <TableRow>{['Slot', 'Item', 'Stats', 'Score', 'Change', 'Assessment', 'Sources', ''].map((h, i) => <TableCell key={i}>{h}</TableCell>)}</TableRow>
                                </TableHead>
                                <TableBody>
                                    {data.slots.flatMap(slot => [
                                        <TableRow key={`slot-${slot.slot}`} sx={{ bgcolor: 'action.hover' }}>
                                            <TableCell><strong>{slot.slotName}</strong></TableCell>
                                            <TableCell>{slot.equipped ? slot.equipped.name : Number(data.equipmentCompleteness) === 2 ? 'Empty' : 'Not observed'}</TableCell>
                                            <TableCell>{slot.equipped ? stats(slot.equipped.stats) : '—'}</TableCell>
                                            <TableCell>{score(slot.currentScore)}</TableCell>
                                            <TableCell>Worn</TableCell>
                                            <TableCell />
                                            <TableCell />
                                            <TableCell>
                                                {slot.goalItem != null && (
                                                    <Box sx={{ display: 'flex', gap: 0.5 }}>
                                                        <Button size='small' disabled={busy} onClick={() => close(slot, 0)}>Goal acquired</Button>
                                                        <Button size='small' disabled={busy} onClick={() => close(slot, 1)}>Abandon goal</Button>
                                                    </Box>
                                                )}
                                            </TableCell>
                                        </TableRow>,
                                        ...slot.candidates.map(candidate => (
                                            <TableRow key={`slot-${slot.slot}-${candidate.item}`}>
                                                <TableCell />
                                                <TableCell>
                                                    {candidate.name}
                                                    {candidate.isGoal && <Chip size='small' color='info' label='Goal' sx={{ ml: 1 }} />}
                                                    {candidate.heldByCharacter && <Chip size='small' color='success' variant='outlined' label='Held' sx={{ ml: 1 }} />}
                                                </TableCell>
                                                <TableCell>
                                                    {stats(candidate.stats)}
                                                    {candidate.statDeltas.length > 0 && <Typography variant='caption' color='text.secondary' component='div'>{stats(candidate.statDeltas, true)}</Typography>}
                                                </TableCell>
                                                <TableCell>{score(candidate.score)}</TableCell>
                                                <TableCell>{signed(candidate.delta)}{percent(candidate.significance)}</TableCell>
                                                <TableCell>
                                                    <Chip size='small' color={candidate.recommended ? 'success' : 'default'} variant={candidate.recommended ? 'filled' : 'outlined'} label={label(upgradeBuckets, candidate.bucket)} />
                                                    {candidate.notRecommendedReasons.map(reason => <Typography key={reason} variant='caption' color='text.secondary' component='div'>{reason}</Typography>)}
                                                </TableCell>
                                                <TableCell>
                                                    {candidate.sourceUnknown ? 'Source unknown' : candidate.paths.map(path => label(acquisitionKinds, path.kind)).join(', ')}
                                                    {candidate.ownedByAlts.length > 0 && <Typography variant='caption' color='text.secondary' component='div'>Held by {candidate.ownedByAlts.map(o => String(o.name)).join(', ')}</Typography>}
                                                </TableCell>
                                                <TableCell>
                                                    <Box sx={{ display: 'flex', gap: 0.5 }}>
                                                        <Button size='small' onClick={() => setOpen(candidate)}>Acquisition</Button>
                                                        {!candidate.isGoal && <Button size='small' disabled={busy} onClick={() => goalFor(slot, candidate)}>Set goal</Button>}
                                                    </Box>
                                                </TableCell>
                                            </TableRow>
                                        )),
                                    ])}
                                </TableBody>
                            </Table>
                        </TableContainer>
                    </Panel>
                    <Notes title='Not modeled in the score' items={data.notModeled} />
                    <PathsDrawer candidate={open} onClose={() => setOpen(undefined)} />
                </Box>
            )}
        </QueryState>
    );
};
