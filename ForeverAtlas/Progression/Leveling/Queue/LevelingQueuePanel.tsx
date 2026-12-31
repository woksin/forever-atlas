// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import type { Guid } from '@cratis/fundamentals';
import { PlayWindowsInWorkspace } from '../../../Agenda/PlayWindows/Setting/Setting';
import { useNow } from '../../../Agenda/useNow';
import type { CharacterDirectoryEntry } from '../../../Characters/Roster/Directory/Directory';
import { formatRelative } from '../../../Design/format';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { FoldedPanel } from '../../../Design/Planning';
import { DemoChip } from '../../progressionShared';
import { TrainingBillLine } from '../../Training/Visits/TrainingVisitsPanel';
import { levelingEtaText } from '../Eta/levelingEtaText';
import { formatPlayed } from '../formatPlayed';
import { LevelPaceRange } from '../LevelPaceRange';
import { levelingText } from '../levelingText';
import { SetLevelingQueueOrder } from '../Ordering/Ordering';
import type { TargetClock } from '../Targets/LevelingTargetSummary';
import { levelingTargetText } from '../Targets/levelingTargetText';
import { useTargetOutlooks, type LevelingTargetOutlook } from '../Targets/useTargetOutlooks';
import { LevelingQueueInWorkspace, type LevelingQueueEntry } from './Queue';
import { levelingQueueText } from './levelingQueueText';
import { LevelingQueueViewModel } from './LevelingQueueViewModel';
import './LevelingQueuePanel.css';

const QueueEvidence = ({ entry }: { entry: LevelingQueueEntry }) => {
    const text = useTranslation(levelingQueueText);
    const etaText = useTranslation(levelingEtaText);
    const { played } = useTranslation(levelingText);
    const { fill, locale } = useMessageFormat();
    const { eta: { level }, levelObservedAt, totalPlayedSeconds, playedObservedAt, targetLevel: target, playedEstimate, calendarEstimate } = entry;

    return <div className='leveling-queue__evidence'>
        <p className='leveling-queue__body'>
            {level != null && levelObservedAt
                ? fill(text.observedLevel, { level, age: formatRelative(levelObservedAt, undefined, locale) })
                : etaText.noLevel}
        </p>
        <p className='leveling-queue__body'>
            {totalPlayedSeconds != null && playedObservedAt
                ? fill(text.playedTotal, { duration: formatPlayed(totalPlayedSeconds, played), age: formatRelative(playedObservedAt, undefined, locale) })
                : text.playedUnknown}
        </p>
        {entry.bill && <TrainingBillLine bill={entry.bill} />}
        {target != null && level != null && (target === level ? (
            <p className='leveling-queue__body'>{fill(etaText.capReached, { level })}</p>
        ) : (
            <>
                <h6 className='leveling-queue__estimate'>{fill(text.estimate, { target })}</h6>
                {playedEstimate && calendarEstimate && <div className='leveling-queue__ranges'>
                    <LevelPaceRange label={etaText.played} sample={etaText.playedSample} pace={playedEstimate} />
                    <LevelPaceRange label={etaText.calendar} sample={etaText.calendarSample} pace={calendarEstimate} />
                </div>}
            </>
        ))}
    </div>;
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
    return <li>
        <Surface className='leveling-queue__row'>
            <div className='leveling-queue__actions'>
                <h6 className='leveling-queue__rank'>{fill(text.rank, { position, name })}</h6>
                <DemoChip isDemo={isDemo} />
            </div>
            {entry ? <QueueEvidence entry={entry} /> : <p className='leveling-queue__body leveling-queue__muted'>{text.afterSaving}</p>}
            {targetEditor}
            <div className='leveling-queue__actions'>
                <Button variant='ghost' size='small' aria-label={fill(text.moveUpCharacter, { name })}
                    disabled={busy || position === 1} onClick={() => onMove(-1)}>{text.moveUp}</Button>
                <Button variant='ghost' size='small' aria-label={fill(text.moveDownCharacter, { name })}
                    disabled={busy || position === count} onClick={() => onMove(1)}>{text.moveDown}</Button>
                <Button variant='ghost' size='small' aria-label={fill(text.removeCharacter, { name })}
                    disabled={busy} onClick={onRemove}>{text.remove}</Button>
            </div>
        </Surface>
    </li>;
};

type QueueEditorProps = {
    workspaceId: Guid;
    roster: readonly CharacterDirectoryEntry[];
    rows: readonly LevelingQueueEntry[];
    targets?: readonly LevelingTargetOutlook[];
    clock: TargetClock;
    renderTargetEditor: (props: { characterId: Guid; maximumLevel: number; target?: LevelingTargetOutlook; clock: TargetClock }) => ReactNode;
};

const QueueEditor = withViewModel<LevelingQueueViewModel, QueueEditorProps>(LevelingQueueViewModel, ({ viewModel: queue, props }) => {
    const { workspaceId, roster, rows, targets, clock, renderTargetEditor } = props;
    const text = useTranslation(levelingQueueText);
    const [command, setValues] = SetLevelingQueueOrder.use();
    const { busy, errors, succeeded, addVersion } = queue;
    const addId = useId();
    const characters = new Map(roster.map(character => [character.id.toString(), character]));
    const entries = new Map(rows.map(entry => [entry.characterId.toString(), entry]));
    const targetsById = new Map(targets?.map(target => [target.target.characterId.toString(), target]));
    const saved = rows.map(entry => entry.characterId);
    const order = queue.orderFor(saved, new Set(characters.keys()));
    const queued = new Set(order.map(id => id.toString()));
    const available = roster.filter(character => !queued.has(character.id.toString()));
    const changed = queue.hasChanges(order, saved);

    const save = () => queue.save(command, () => setValues({ workspaceId, characterIds: order }), text.failed);

    return <>
        {order.length === 0 ? <p className='leveling-queue__empty leveling-queue__muted'>{text.empty}</p> : (
            <ol className='leveling-queue__list' role='list'>
                {order.map((id, index) => {
                    const key = id.toString();
                    const entry = entries.get(key);
                    const character = characters.get(key);
                    return <QueueRow key={key} position={index + 1} count={order.length} busy={busy}
                        name={String(entry?.name ?? character?.name)} isDemo={entry?.eta.isDemo ?? character?.isDemo}
                        entry={entry} targetEditor={entry && targets && renderTargetEditor({ characterId: id,
                            maximumLevel: entry.eta.levelCap ?? 60, target: targetsById.get(key), clock })}
                        onMove={offset => queue.move(order, index, offset)}
                        onRemove={() => queue.remove(order, id)} />;
                })}
            </ol>
        )}
        <div className='leveling-queue__actions'>
            <div className='leveling-queue__add'>
                <label id={`${addId}-label`} htmlFor={addId}>{text.add}</label>
                <Dropdown<string | number | null> id={addId} aria-labelledby={`${addId}-label`} value={addVersion}
                    placeholder='' disabled={busy || available.length === 0}
                    pt={{ trigger: { className: 'leveling-queue__add-trigger' } }}
                    options={available.map(character => ({
                        value: character.id.toString(),
                        label: `${String(character.name)} · ${character.id.toString().slice(0, 8)}`,
                    }))} optionValue='value' optionLabel='label'
                    onChange={value => {
                        const character = typeof value === 'string' ? characters.get(value) : undefined;
                        if (!character) return;
                        queue.add(order, character.id);
                    }} />
            </div>
            <Button disabled={busy || !changed} onClick={() => void save()}>{text.save}</Button>
            <Button variant='ghost' disabled={busy || !changed} onClick={() => queue.discard()}>{text.discard}</Button>
        </div>
        {succeeded && !changed && <div role='alert'><Message severity='success' text={text.saved} live={false} /></div>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
    </>;
});

/** Workspace queue, independent of the currently selected character. */
export const LevelingQueuePanel = ({ workspaceId, roster, renderTargetEditor }: Pick<QueueEditorProps, 'workspaceId' | 'roster' | 'renderTargetEditor'>) => {
    const text = useTranslation(levelingQueueText);
    const etaText = useTranslation(levelingEtaText);
    const targetText = useTranslation(levelingTargetText);
    const now = useNow();
    const targets = useTargetOutlooks(workspaceId);
    const targetsPending = targets.isPerforming || !targets.isReady;
    const [availability] = PlayWindowsInWorkspace.use({ workspaceId });
    const windows = availability.isSuccess && availability.isAuthorized && !availability.isPerforming
        ? availability.data.find(row => row.id.toString() === workspaceId.toString())?.windows ?? [] : undefined;
    const clock = { now, zone: Intl.DateTimeFormat().resolvedOptions().timeZone, windows };
    const [result] = LevelingQueueInWorkspace.use({ workspaceId });
    const active = roster.filter(character => character.workspaceId.toString() === workspaceId.toString());
    return <FoldedPanel title={text.title}>
        <p className='leveling-queue__body'>{text.intro}</p>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            <QueueEditor workspaceId={workspaceId} roster={active} rows={result.data} clock={clock}
                targets={!targetsPending && targets.isSuccess && targets.isAuthorized ? targets.data : undefined} renderTargetEditor={renderTargetEditor} />
            {result.data.length > 0 && <QueryState isReady={targets.isReady} isPerforming={targetsPending} hasData={targets.isReady && targets.hasData}
                isAuthorized={targets.isAuthorized} isSuccess={targets.isSuccess}>
                {targets.data.length > 0 && <span className='progression-caption'>{targetText.capacityNote}</span>}
            </QueryState>}
            {result.data.length > 0 && <span className='progression-caption'>{etaText.method}</span>}
        </QueryState>
        <span className='progression-caption'>{text.restedNote}</span>
    </FoldedPanel>;
};
