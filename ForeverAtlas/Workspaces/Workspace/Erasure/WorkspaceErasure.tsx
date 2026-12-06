import { useEffect, useState } from 'react';
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { hasDirectLoopbackSession, hasHostCodeSession } from '../../../Security/localSession';
import { workspacesText } from '../../workspacesText';
import { ConnectorCredentialSettings } from './ConnectorCredentialSettings';

type Status = {
    stage: number;
    sourceCount: number;
    redactedSourceCount: number;
    residuals: Record<string, number>;
    connectorCleanup: number;
    connectorFilesSkipped: number;
};

const marker = 'fa.lastDeletedWorkspace';
export const rememberDeletedWorkspace = (id: string) => sessionStorage.setItem(marker, id);
export const recentlyDeletedWorkspace = () => sessionStorage.getItem(marker);

const localRead = { headers: { 'X-Forever-Atlas-Request': '1' }, referrerPolicy: 'origin', credentials: 'same-origin', cache: 'no-store' } as const;

export const WorkspaceErasure = ({ id }: { id: string }) => {
    const { erasure: text } = useTranslation(workspacesText);
    const hostCode = hasHostCodeSession();
    const [open, setOpen] = useState(false);
    const [status, setStatus] = useState<Status | null>(null);
    const [confirmation, setConfirmation] = useState('');
    const [code, setCode] = useState('');
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const path = `/api/workspaces/${encodeURIComponent(id)}/erasure`;
    const terminal = status?.stage === 5 || status?.stage === 6;
    const stopped = !status || terminal;

    useEffect(() => {
        if (!open) return;
        const abort = new AbortController();
        const load = async () => {
            try {
                const response = await fetch(path, { ...localRead, signal: abort.signal });
                if (response.ok && response.status !== 204 && !abort.signal.aborted) setStatus(await response.json() as Status | null);
            } catch { /* Retry only while the dialog is open. */ }
        };
        void load();
        const timer = window.setInterval(() => void load(), 2000);
        return () => { abort.abort(); window.clearInterval(timer); };
    }, [open, path]);

    if (!hasDirectLoopbackSession() && !hostCode) return null;

    const requestCode = async () => {
        try {
            if (!(await fetch(`${path}/owner-code`, { method: 'POST' })).ok) setFailed(true);
        } catch { setFailed(true); }
    };

    const start = () => {
        setOpen(true);
        setFailed(false);
        if (hostCode) void requestCode();
    };

    const submit = async () => {
        setBusy(true);
        setFailed(false);
        try {
            const response = await fetch(terminal ? `${path}/retry` : path, {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ confirmation, ownerCode: hostCode ? code : null }),
            });
            if (!response.ok) { setFailed(true); return; }
            setStatus({ stage: 0, sourceCount: 0, redactedSourceCount: 0, residuals: {}, connectorCleanup: 0, connectorFilesSkipped: 0 });
        } catch { setFailed(true); }
        finally { setBusy(false); setCode(''); setConfirmation(''); }
    };

    return <>
        <Button color='error' variant='outlined' onClick={start}>{text.open}</Button>
        <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth='sm' aria-labelledby='workspace-erasure-title'>
            <DialogTitle id='workspace-erasure-title'>{text.open}</DialogTitle>
            <DialogContent>
                <Stack spacing={2}>
                    <Alert severity='warning'>{text.warning}</Alert>
                    {status && <Typography aria-live='polite'>{text.stages[status.stage] ?? text.failed}</Typography>}
                    {status?.stage === 5 && <>
                        <Typography variant='subtitle2'>{text.erased}</Typography>
                        <Typography>{text.sources}: {status.redactedSourceCount} / {status.sourceCount}</Typography>
                        <Typography variant='subtitle2'>{text.pending}</Typography>
                        <Typography>{status.connectorCleanup === 1 ? text.connectorDone : text.connectorPending}</Typography>
                        {status.connectorFilesSkipped > 0 && <Typography>{text.connectorSkipped}: {status.connectorFilesSkipped}</Typography>}
                        <Typography variant='subtitle2'>{text.retained}</Typography>
                        <ul>{Object.keys(status.residuals).filter(category => category !== 'ConnectorFiles' || status.connectorCleanup !== 1 || status.connectorFilesSkipped > 0).map(category => <li key={category}>{text.residuals[category as keyof typeof text.residuals] ?? text.unverified}</li>)}</ul>
                        <Typography variant='subtitle2'>{text.manual}</Typography>
                        <Typography>{text.manualSteps}</Typography>
                    </>}
                    {stopped && <>
                        <TextField label={text.confirmation} value={confirmation} onChange={event => setConfirmation(event.target.value)} disabled={busy} />
                        {hostCode && <>
                            <Typography>{text.hostHelp}</Typography>
                            <Button onClick={() => void requestCode()} disabled={busy}>{text.requestCode}</Button>
                            <TextField label={text.code} type='password' autoComplete='off' value={code} onChange={event => setCode(event.target.value)} disabled={busy} />
                        </>}
                    </>}
                    {open && status?.connectorCleanup !== 1 && <ConnectorCredentialSettings workspace={id} />}
                    {failed && <Alert severity='error'>{text.failed}</Alert>}
                </Stack>
            </DialogContent>
            <DialogActions>
                <Button onClick={() => setOpen(false)}>{text.close}</Button>
                {stopped && <Button color='error' onClick={() => void submit()}
                    disabled={busy || confirmation !== 'ERASE' || (hostCode && !code)}>{terminal ? text.retry : text.open}</Button>}
            </DialogActions>
        </Dialog>
    </>;
};
