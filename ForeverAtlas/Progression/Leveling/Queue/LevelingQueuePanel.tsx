// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { PlayWindowsInWorkspace } from '../../../Agenda/PlayWindows/Setting/Setting';
import { useNow } from '../../../Agenda/useNow';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DemoChip, Panel } from '../../progressionShared';
import { TrainingBillLine } from '../../Training/Visits/TrainingVisitsPanel';
import { levelingEtaText } from '../Eta/levelingEtaText';
import { formatPlayed } from '../formatPlayed';
import { LevelPaceRange } from '../LevelPaceRange';
import { levelingText } from '../levelingText';
import { SetLevelingQueueOrder } from '../Ordering/Ordering';
import { LevelingQueueInWorkspace, type LevelingQueueEntry } from './Queue';
import { LevelingTargetEditor } from '../Targets/LevelingTargetEditor';
import type { TargetClock } from '../Targets/LevelingTargetSummary';
import { LevelingTargetsInWorkspace, type LevelingTargetOutlook } from '../Targets/Targets';
import { levelingTargetText } from '../Targets/levelingTargetText';
import { levelingQueueText } from './levelingQueueText';

const QueueEvidence = ({ entry }: { entry: LevelingQueueEntry }) => {
    const text = useTranslation(levelingQueueText);
    const etaText = useTranslation(levelingEtaText);
    const { played } = useTranslation(levelingText);
    const { fill, locale } = useMessageFormat();
    const { eta: { level }, levelObservedAt, totalPlayedSeconds, playedObservedAt, targetLevel: target, playedEstimate, calendarEstimate } = entry;

    return <Stack spacing={0.75}>
        <Typography variant='body2'>
            {level != null && levelObservedAt
                ? fill(text.observedLevel, { level, age: formatRelative(levelObservedAt, undefined, locale) })
                : etaText.noLevel}
        </Typography>
        <Typography variant='body2'>
            {totalPlayedSeconds != null && playedObservedAt
                ? fill(text.playedTotal, { duration: formatPlayed(totalPlayedSeconds, played), age: formatRelative(playedObservedAt, undefined, locale) })
                : text.playedUnknown}
        </Typography>
        {entry.bill && <TrainingBillLine bill={entry.bill} />}
        {target != null && level != null && (target === level ? (
            <Typography variant='body2'>{fill(etaText.capReached, { level })}</Typography>
        ) : (
            <>
                <Typography variant='subtitle2'>{fill(text.estimate, { target })}</Typography>
                {playedEstimate && calendarEstimate && <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                    <LevelPaceRange label={etaText.played} sample={etaText.playedSample} pace={playedEstimate} />
                    <LevelPaceRange label={etaText.calendar} sample={etaText.calendarSample} pace={calendarEstimate} />
                </Stack>}
            </>
        ))}
    </Stack>;
};

type QueueRowProps = {
    position: number;
    count: number;
    name: string;
    isDemo?: boolean;
    entry?: LevelingQueueEntry;
    targetEditor?: ReactNode;
    busy: boolean;
    onMove: (offset: number) => void;
    onRemove: () => void;
};

const QueueRow = ({ position, count, name, isDemo, entry, targetEditor, busy, onMove, onRemove }: QueueRowProps) => {
    const text = useTranslation(levelingQueueText);
    const { fill } = useMessageFormat();
    return <Paper component='li' variant='outlined' sx={{ p: 1.5 }}>
        <Stack spacing={1}>
            <Stack direction='row' spacing={1} alignItems='center'>
                <Typography variant='subtitle1'>{fill(text.rank, { position, name })}</Typography>
                <DemoChip isDemo={isDemo} />
            </Stack>
            {entry ? <QueueEvidence entry={entry} /> : <Typography variant='body2' color='text.secondary'>{text.afterSaving}</Typography>}
            {targetEditor}
            <Stack direction='row' gap={1} flexWrap='wrap'>
                <Button size='small' aria-label={fill(text.moveUpCharacter, { name })}
                    disabled={busy || position === 1} onClick={() => onMove(-1)}>{text.moveUp}</Button>
                <Button size='small' aria-label={fill(text.moveDownCharacter, { name })}
                    disabled={busy || position === count} onClick={() => onMove(1)}>{text.moveDown}</Button>
                <Button size='small' aria-label={fill(text.removeCharacter, { name })}
                    disabled={busy} onClick={onRemove}>{text.remove}</Button>
            </Stack>
        </Stack>
    </Paper>;
};

type QueueEditorProps = {
    workspaceId: Guid;
    roster: readonly CharacterDirectoryEntry[];
    rows: readonly LevelingQueueEntry[];
    targets?: readonly LevelingTargetOutlook[];
    clock: TargetClock;
};

const QueueEditor = ({ workspaceId, roster, rows, targets, clock }: QueueEditorProps) => {
    const text = useTranslation(levelingQueueText);
    const [command, setValues] = SetLevelingQueueOrder.use();
    const { run, busy, errors, succeeded } = useCommandRunner(text.failed);
    const [draft, setDraft] = useState<Guid[]>();
    const characters = new Map(roster.map(character => [character.id.toString(), character]));
    const entries = new Map(rows.map(entry => [entry.characterId.toString(), entry]));
    const targetsById = new Map(targets?.map(target => [target.target.characterId.toString(), target]));
    const saved = rows.map(entry => entry.characterId);
    const order = draft?.filter(id => characters.has(id.toString())) ?? saved;
    const queued = new Set(order.map(id => id.toString()));
    const available = roster.filter(character => !queued.has(character.id.toString()));
    const changed = order.length !== saved.length || order.some((id, index) => id.toString() !== saved[index]?.toString());

    const move = (index: number, offset: number) => {
        const next = [...order];
        next.splice(index + offset, 0, ...next.splice(index, 1));
        setDraft(next);
    };

    const save = async () => {
        const accepted = await run(async () => {
            setValues({ workspaceId, characterIds: order });
            return { isSuccess: (await command.execute()).isSuccess };
        });
        if (accepted) setDraft(undefined);
    };

    return <>
        {order.length === 0 ? <Typography color='text.secondary'>{text.empty}</Typography> : (
            <Stack component='ol' spacing={1} sx={{ m: 0, p: 0, listStyle: 'none' }}>
                {order.map((id, index) => {
                    const key = id.toString();
                    const entry = entries.get(key);
                    const character = characters.get(key);
                    return <QueueRow key={key} position={index + 1} count={order.length} busy={busy}
                        name={String(entry?.name ?? character?.name)} isDemo={entry?.eta.isDemo ?? character?.isDemo}
                        entry={entry} targetEditor={entry && targets && <LevelingTargetEditor workspaceId={workspaceId} characterId={id}
                            maximumLevel={entry.eta.levelCap ?? 60} target={targetsById.get(key)} clock={clock} />}
                        onMove={offset => move(index, offset)}
                        onRemove={() => setDraft(order.filter(other => other.toString() !== key))} />;
                })}
            </Stack>
        )}
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
            <TextField select size='small' label={text.add} value='' disabled={busy || available.length === 0}
                onChange={event => {
                    const character = characters.get(event.target.value);
                    if (character) setDraft([...order, character.id]);
                }} sx={{ minWidth: 220 }}>
                {available.map(character => <MenuItem key={character.id.toString()} value={character.id.toString()}>
                    {String(character.name)} · {character.id.toString().slice(0, 8)}
                </MenuItem>)}
            </TextField>
            <Button variant='contained' disabled={busy || !changed} onClick={() => void save()}>{text.save}</Button>
            <Button disabled={busy || !changed} onClick={() => setDraft(undefined)}>{text.discard}</Button>
        </Box>
        {succeeded && !changed && <Alert severity='success'>{text.saved}</Alert>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </>;
};

/** Workspace queue, independent of the currently selected character. */
export const LevelingQueuePanel = ({ workspaceId, roster }: Pick<QueueEditorProps, 'workspaceId' | 'roster'>) => {
    const text = useTranslation(levelingQueueText);
    const etaText = useTranslation(levelingEtaText);
    const targetText = useTranslation(levelingTargetText);
    const now = useNow();
    const [targets] = LevelingTargetsInWorkspace.use({ workspaceId });
    const [availability] = PlayWindowsInWorkspace.use({ workspaceId });
    const windows = availability.isSuccess && availability.isAuthorized && !availability.isPerforming
        ? availability.data.find(row => row.id.toString() === workspaceId.toString())?.windows ?? [] : undefined;
    const clock = { now, zone: Intl.DateTimeFormat().resolvedOptions().timeZone, windows };
    const [result] = LevelingQueueInWorkspace.use({ workspaceId });
    const active = roster.filter(character => character.workspaceId.toString() === workspaceId.toString());
    return <Panel title={text.title}>
        <Typography variant='body2'>{text.intro}</Typography>
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            <QueueEditor workspaceId={workspaceId} roster={active} rows={result.data} clock={clock}
                targets={targets.isSuccess && targets.isAuthorized ? targets.data : undefined} />
            {result.data.length > 0 && <QueryState isPerforming={targets.isPerforming} hasData={targets.hasData}
                isAuthorized={targets.isAuthorized} isSuccess={targets.isSuccess}>
                {targets.data.length > 0 && <Typography variant='caption' color='text.secondary'>{targetText.capacityNote}</Typography>}
            </QueryState>}
            {result.data.length > 0 && <Typography variant='caption' color='text.secondary'>{etaText.method}</Typography>}
        </QueryState>
        <Typography variant='caption' color='text.secondary'>{text.restedNote}</Typography>
    </Panel>;
};
