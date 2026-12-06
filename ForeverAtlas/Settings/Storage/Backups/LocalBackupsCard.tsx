// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Dialog, DialogActions, DialogContent, DialogTitle, FormControlLabel, Stack, Switch,
    TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useEffect, useState } from 'react';
import { CardTable } from '../../../Design/CardTable';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { hasDirectLoopbackSession } from '../../../Security/localSession';
import { WorkspaceImport } from '../../../Workspaces/Workspace/Import/WorkspaceImport';
import { backupText } from './backupText';

const root = '/api/storage/workspace-backups';
const options = { headers: { 'X-Forever-Atlas-Request': '1' }, cache: 'no-store', redirect: 'error' } as const;

interface Preferences { enabled: boolean; intervalDays: number; keepLast: number; beforeUpdate: boolean }
interface Point { workspace: string; id: string; time: string; status: 'ready' | 'failed' | 'unavailable'; bytes?: number }
interface Overview { preferences: Preferences; points: Point[]; failure?: 'startup' | 'scheduled' | 'prepare' }

const getOverview = async (signal?: AbortSignal): Promise<Overview> => {
    const response = await fetch(root, { ...options, ...(signal ? { signal } : {}) });
    if (!response.ok) throw new Error();
    return response.json() as Promise<Overview>;
};

const getRestoreFile = async (point: Point): Promise<Blob> => {
    const response = await fetch(`${root}/${point.workspace}/${point.id}/download`, options);
    if (!response.ok) throw new Error();
    return response.blob();
};

const RestorePointTable = ({ points, names, restore }: {
    points: Point[]; names: ReadonlyMap<string, string>; restore: (point: Point) => void;
}) => {
    const text = useTranslation(backupText);
    const format = useMessageFormat();
    const number = new Intl.NumberFormat(format.locale);
    const local = hasDirectLoopbackSession();
    return points.length === 0 ? <Typography role='status'>{text.empty}</Typography> : <>
        {!local && <Typography color='text.secondary'>{text.restoreLocal}</Typography>}
        <CardTable size='small' aria-label={text.points}>
            <TableHead><TableRow>
                <TableCell>{text.time}</TableCell><TableCell>{text.workspace}</TableCell>
                <TableCell align='right'>{text.size}</TableCell><TableCell>{text.status}</TableCell>
            </TableRow></TableHead>
            <TableBody>{points.map(point => <TableRow key={point.id}>
                <TableCell>{format.instant(point.time)}</TableCell>
                <TableCell sx={{ overflowWrap: 'anywhere' }}>{names.get(point.workspace) ?? point.workspace}</TableCell>
                <TableCell align='right'>{point.bytes == null ? '—' : number.format(point.bytes)}</TableCell>
                <TableCell>
                    {point.status === 'ready' ? text.ready : point.status === 'failed' ? text.failed : text.unreadable}
                    {local && point.status === 'ready' && <Button onClick={() => restore(point)}>{text.restore}</Button>}
                </TableCell>
            </TableRow>)}</TableBody>
        </CardTable>
    </>;
};

export const LocalBackupsCard = ({ names, onRestored }: { names: ReadonlyMap<string, string>; onRestored: (workspace: string) => void }) => {
    const text = useTranslation(backupText);
    const [overview, setOverview] = useState<Overview>();
    const [draft, setDraft] = useState<Preferences>();
    const [unavailable, setUnavailable] = useState(false);
    const [busy, setBusy] = useState(false);
    const [notice, setNotice] = useState<'saved' | 'prepared' | 'changeFailed' | 'prepareFailed'>();
    const [point, setPoint] = useState<Point>();

    useEffect(() => {
        const abort = new AbortController();
        const load = () => void getOverview(abort.signal).then(result => {
            if (!abort.signal.aborted) { setOverview(result); setUnavailable(false); }
        }).catch(() => { if (!abort.signal.aborted) setUnavailable(true); });
        load();
        const timer = window.setInterval(load, 30_000);
        return () => { abort.abort(); window.clearInterval(timer); };
    }, []);

    const preferences = draft ?? overview?.preferences;
    const change = async (kind: 'save' | 'prepare') => {
        if (busy || !preferences) return;
        setBusy(true);
        setNotice(undefined);
        try {
            const response = await fetch(`${root}/${kind === 'save' ? 'preferences' : 'prepare'}`, kind === 'save'
                ? { ...options, method: 'PUT', headers: { ...options.headers, 'Content-Type': 'application/json' }, body: JSON.stringify(preferences) }
                : { ...options, method: 'POST' });
            if (!response.ok) { setNotice(kind === 'save' ? 'changeFailed' : 'prepareFailed'); }
            else { if (kind === 'save') setDraft(undefined); setNotice(kind === 'save' ? 'saved' : 'prepared'); }
            setOverview(await getOverview());
        } catch {
            setNotice(kind === 'save' ? 'changeFailed' : 'prepareFailed');
        } finally { setBusy(false); }
    };

    const valid = preferences !== undefined && Number.isInteger(preferences.intervalDays) && preferences.intervalDays >= 1 && preferences.intervalDays <= 365 &&
        Number.isInteger(preferences.keepLast) && preferences.keepLast >= 1 && preferences.keepLast <= 30;
    const failure = overview?.failure === 'startup' ? text.startupFailed : overview?.failure === 'scheduled' ? text.scheduledFailed :
        overview?.failure === 'prepare' ? text.prepareFailed : undefined;
    const currentPoint = overview?.points.find(known => known.id === point?.id && known.status === 'ready');

    return <Stack component='section' spacing={1.5} className='atlas-no-print'>
        <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        {unavailable ? <Alert severity='info'>{text.unavailable}</Alert> : !preferences || !overview ? <Typography role='status'>{text.loading}</Typography> : <>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <FormControlLabel label={text.enabled} control={<Switch checked={preferences.enabled} disabled={busy}
                    onChange={(_, enabled) => setDraft({ ...preferences, enabled })} />} />
                <TextField label={text.interval} type='number' size='small' slotProps={{ htmlInput: { min: 1, max: 365 } }}
                    value={preferences.intervalDays || ''} disabled={busy} onChange={event => setDraft({ ...preferences, intervalDays: Number(event.target.value) })} />
                <TextField label={text.keep} type='number' size='small' slotProps={{ htmlInput: { min: 1, max: 30 } }}
                    value={preferences.keepLast || ''} disabled={busy} onChange={event => setDraft({ ...preferences, keepLast: Number(event.target.value) })} />
            </Stack>
            <Box><FormControlLabel label={text.beforeUpdate} control={<Switch checked={preferences.beforeUpdate} disabled={busy}
                onChange={(_, beforeUpdate) => setDraft({ ...preferences, beforeUpdate })} />} /></Box>
            <Stack direction='row' spacing={1}>
                <Button variant='outlined' disabled={busy || !draft || !valid} onClick={() => void change('save')}>{text.save}</Button>
                <Button variant='outlined' disabled={busy || !overview.preferences.beforeUpdate} onClick={() => void change('prepare')}>{text.prepare}</Button>
            </Stack>
            <Typography color='text.secondary'>{text.prepareNote}</Typography>
            {notice === 'prepared' && <Alert severity='success'>{text.prepared}</Alert>}
            {notice === 'changeFailed' && <Alert severity='error'>{text.changeFailed}</Alert>}
            {failure && <Alert severity='warning'>{failure}</Alert>}
            {notice === 'prepareFailed' && failure !== text.prepareFailed && <Alert severity='error'>{text.prepareFailed}</Alert>}
            <RestorePointTable points={overview.points} names={names} restore={setPoint} />
            <Dialog open={!!currentPoint} onClose={() => setPoint(undefined)} fullWidth maxWidth='sm'>
                <DialogTitle>{text.restoreTitle}</DialogTitle>
                <DialogContent>{currentPoint && <WorkspaceImport key={currentPoint.id}
                    restorePoint={{ label: text.preview, load: () => getRestoreFile(currentPoint) }}
                    onImported={workspace => { setPoint(undefined); onRestored(workspace); }} />}</DialogContent>
                <DialogActions><Button onClick={() => setPoint(undefined)}>{text.close}</Button></DialogActions>
            </Dialog>
        </>}
    </Stack>;
};
