// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ArcContext, useTranslation } from '@cratis/arc.react';
import { Button, NumberInput, Switch } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dialog } from '@cratis/components/Dialogs';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useContext, useEffect, useId } from 'react';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { hasDirectLoopbackSession } from '../../../Security/localSession';
import { WorkspaceImport } from '../../../Workspaces/Workspace/Import/WorkspaceImport';
import { LocalBackupsCardViewModel, type BackupPoint } from './LocalBackupsCardViewModel';
import { backupText } from './backupText';
import { PrepareWorkspaceBackups } from './Preparing/Preparing';
import './LocalBackupsCard.css';

const root = '/api/storage/workspace-backups';
const options = { headers: { 'X-Forever-Atlas-Request': '1' }, cache: 'no-store', redirect: 'error' } as const;

// Every workspace keeps its own points, so the list grows with the number of workspaces.
const pointsPerPage = 10;

const getRestoreFile = async (point: BackupPoint): Promise<Blob> => {
    const response = await fetch(`${root}/${point.workspace}/${point.id}/download`, options);
    if (!response.ok) throw new Error();
    return response.blob();
};

const RestorePointTable = ({ points, names, restore }: {
    points: BackupPoint[]; names: ReadonlyMap<string, string>; restore: (point: BackupPoint) => void;
}) => {
    const text = useTranslation(backupText);
    const format = useMessageFormat();
    const number = new Intl.NumberFormat(format.locale);
    const local = hasDirectLoopbackSession();
    const rows = useRowWindow(points, pointsPerPage);
    return points.length === 0 ? <p role='status' className='local-backups__text'>{text.empty}</p> : <>
        {!local && <p className='local-backups__note'>{text.restoreLocal}</p>}
        <NativeCardTable layout='brief' observeRows density='compact' aria-label={text.points}>
            <thead><tr>
                <th scope='col'>{text.time}</th><th scope='col'>{text.workspace}</th>
                <th scope='col' className='local-backups__number'>{text.size}</th><th scope='col'>{text.status}</th>
            </tr></thead>
            <tbody>{rows.shown.map(point => <tr key={point.id.toString()}>
                <td className='native-card-table__title'>{format.instant(point.time)}</td>
                <td className='local-backups__workspace'>{names.get(point.workspace.toString()) ?? point.workspace.toString()}</td>
                <td className='local-backups__number'>{point.bytes == null ? '—' : number.format(point.bytes)}</td>
                <td>
                    {point.status === 'ready' ? text.ready : point.status === 'failed' ? text.failed : text.unreadable}
                    {local && point.status === 'ready' && <Button variant='ghost' onClick={() => restore(point)} label={text.restore} />}
                </td>
            </tr>)}</tbody>
        </NativeCardTable>
        <RowWindowFooter rows={rows} />
    </>;
};

export const LocalBackupsCard = withViewModel<LocalBackupsCardViewModel, { names: ReadonlyMap<string, string>; onRestored: (workspace: string) => void }>(LocalBackupsCardViewModel, ({ viewModel: backups, props: { names, onRestored } }) => {
    const text = useTranslation(backupText);
    const { clientFactory } = useContext(ArcContext);
    const [prepare] = PrepareWorkspaceBackups.use();
    const intervalId = useId();
    const keepId = useId();
    const { overview, draft, unavailable, busy, notice, preferences, validInterval, validKeep, valid, currentPoint } = backups;

    useEffect(() => clientFactory ? backups.watch(clientFactory) : undefined, [backups, clientFactory]);

    const failure = overview?.failure === 'startup' ? text.startupFailed : overview?.failure === 'scheduled' ? text.scheduledFailed :
        overview?.failure === 'prepare' ? text.prepareFailed : undefined;

    return <section className='local-backups atlas-no-print'>
        <h2 className='local-backups__title'>{text.title}</h2>
        <p className='local-backups__note'>{text.intro}</p>
        {unavailable ? <div role='alert'><Message severity='info' text={text.unavailable} live={false} /></div> : !preferences || !overview ? <p role='status' className='local-backups__text'>{text.loading}</p> : <>
            <div className='local-backups__fields'>
                <Switch label={text.enabled} checked={preferences.enabled} disabled={busy}
                    onChange={enabled => backups.edit({ enabled })} />
                <div className='local-backups__field'>
                    <label htmlFor={intervalId}>{text.interval}</label>
                    <NumberInput id={intervalId} value={preferences.intervalDays || null} disabled={busy} maximumFractionDigits={20} useGrouping={false}
                        invalid={!validInterval} onChange={next => backups.edit({ intervalDays: next ?? 0 })} />
                </div>
                <div className='local-backups__field'>
                    <label htmlFor={keepId}>{text.keep}</label>
                    <NumberInput id={keepId} value={preferences.keepLast || null} disabled={busy} maximumFractionDigits={20} useGrouping={false}
                        invalid={!validKeep} onChange={next => backups.edit({ keepLast: next ?? 0 })} />
                </div>
            </div>
            <div><Switch label={text.beforeUpdate} checked={preferences.beforeUpdate} disabled={busy}
                onChange={beforeUpdate => backups.edit({ beforeUpdate })} /></div>
            <div className='local-backups__actions'>
                <Button variant='outline' disabled={busy || !draft || !valid} onClick={() => void backups.save(clientFactory)} label={text.save} />
                <Button variant='outline' disabled={busy || !overview.preferences.beforeUpdate} onClick={() => void backups.prepare(prepare, clientFactory)} label={text.prepare} />
            </div>
            <p className='local-backups__note'>{text.prepareNote}</p>
            {notice === 'prepared' && <div role='alert'><Message severity='success' text={text.prepared} live={false} /></div>}
            {notice === 'changeFailed' && <Message severity='error' text={text.changeFailed} />}
            {failure && <div role='alert'><Message severity='warn' text={failure} live={false} /></div>}
            {notice === 'prepareFailed' && failure !== text.prepareFailed && <Message severity='error' text={text.prepareFailed} />}
            <RestorePointTable points={overview.points} names={names} restore={point => backups.select(point)} />
            <Dialog title={text.restoreTitle} visible={!!currentPoint} buttons={null} dismissable width='min(600px, 100vw)'
                closeAriaLabel={text.close} onClose={() => backups.select(undefined)}>
                {currentPoint && <WorkspaceImport key={currentPoint.id.toString()}
                    restorePoint={{ label: text.preview, load: () => getRestoreFile(currentPoint) }}
                    onImported={workspace => { backups.select(undefined); onRestored(workspace); }} />}
                <div className='local-backups__dialog-actions'><Button variant='ghost' onClick={() => backups.select(undefined)} label={text.close} /></div>
            </Dialog>
        </>}
    </section>;
});
