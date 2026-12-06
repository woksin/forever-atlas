import { useEffect, useId, useState } from 'react';
import { Alert, Button, Dialog, DialogActions, DialogContent, DialogTitle, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { hasDirectLoopbackSession, hasHostCodeSession } from '../../../Security/localSession';
import { workspacesText } from '../../workspacesText';
import { ConnectorCredentialSettings } from './ConnectorCredentialSettings';

type Status = {
    erasureId?: string;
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

export const WorkspaceErasure = ({ id }: { id?: string }) => {
    const { erasure: text } = useTranslation(workspacesText);
    const titleId = useId();
    const direct = hasDirectLoopbackSession();
    const hostCode = hasHostCodeSession();
    const lookupOnly = id === undefined;
    const [workspaceInput, setWorkspaceInput] = useState('');
    const [open, setOpen] = useState(false);
    const [status, setStatus] = useState<Status | null>(null);
    const [confirmation, setConfirmation] = useState('');
    const [code, setCode] = useState('');
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const workspace = id ?? workspaceInput.trim();
    const path = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(workspace)
        ? `/api/workspaces/${encodeURIComponent(workspace)}/erasure` : undefined;
    const canRead = direct || (!lookupOnly && hostCode);
    const terminal = status?.stage === 5 || status?.stage === 6;
    const stopped = !status || terminal;

    useEffect(() => {
        if (!open || !path || !canRead) return;
        const abort = new AbortController();
        const load = async () => {
            try {
                const response = await fetch(path, { ...localRead, signal: abort.signal });
                const next = response.ok && response.status !== 204 ? await response.json() as Status | null : null;
                if (!abort.signal.aborted) setStatus(next);
            } catch { /* Retry only while the dialog is open. */ }
        };
        void load();
        const timer = window.setInterval(() => void load(), 2000);
        return () => { abort.abort(); window.clearInterval(timer); };
    }, [open, path, canRead]);

    if (!canRead) return null;

    const requestCode = async () => {
        try {
            if (!(await fetch(`${path}/owner-code`, { method: 'POST' })).ok) setFailed(true);
        } catch { setFailed(true); }
    };

    const start = () => {
        setOpen(true);
        setStatus(null);
        setFailed(false);
        if (hostCode) void requestCode();
    };

    const submit = async () => {
        if (!path) return;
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

    const title = lookupOnly ? text.connectorVerify : text.open;
    const showConnectorStatus = direct ? lookupOnly || status !== null : status?.stage === 5;

    return <>
        <Button color={lookupOnly ? 'primary' : 'error'} variant='outlined' onClick={start}>{title}</Button>
        <Dialog open={open} onClose={() => setOpen(false)} fullWidth maxWidth='sm' aria-labelledby={titleId}>
            <DialogTitle id={titleId}>{title}</DialogTitle>
            <DialogContent>
                <Stack spacing={2}>
                    {lookupOnly ? <TextField label={text.connectorWorkspace} value={workspaceInput} onChange={event => {
                        setStatus(null);
                        setWorkspaceInput(event.target.value);
                    }} /> : <Alert severity='warning'>{text.warning}</Alert>}
                    {status && <Typography aria-live='polite'>{text.stages[status.stage] ?? text.failed}</Typography>}
                    {!lookupOnly && status?.stage === 5 && <>
                        <Typography variant='subtitle2'>{text.erased}</Typography>
                        <Typography>{text.sources}: {status.redactedSourceCount} / {status.sourceCount}</Typography>
                        <Typography variant='subtitle2'>{text.pending}</Typography>
                    </>}
                    {showConnectorStatus && <>
                        <Typography aria-live='polite'>{status?.connectorCleanup === 1 ? text.connectorDone : status ? text.connectorPending : text.connectorNotVerified}</Typography>
                        {direct && status?.connectorCleanup === 1 && status.erasureId && <>
                            <Typography>{text.connectorFinish}</Typography>
                            <Typography component='code'>{`Connector finish-erasure-cleanup ${status.erasureId}`}</Typography>
                        </>}
                        {!!status?.connectorFilesSkipped && <Typography>{text.connectorSkipped}: {status.connectorFilesSkipped}</Typography>}
                        {!!status?.residuals.ConnectorCredentialDigest && <Alert severity='warning'>{text.connectorDigestPending}</Alert>}
                    </>}
                    {!lookupOnly && status?.stage === 5 && <>
                        <Typography variant='subtitle2'>{text.retained}</Typography>
                        <ul>{Object.keys(status.residuals).filter(category => category !== 'ConnectorCredentialDigest' && (category !== 'ConnectorFiles' || status.connectorCleanup !== 1 || status.connectorFilesSkipped > 0)).map(category => <li key={category}>{text.residuals[category as keyof typeof text.residuals] ?? text.unverified}</li>)}</ul>
                        <Typography variant='subtitle2'>{text.manual}</Typography>
                        <Typography>{text.manualSteps}</Typography>
                    </>}
                    {!lookupOnly && stopped && <>
                        <TextField label={text.confirmation} value={confirmation} onChange={event => setConfirmation(event.target.value)} disabled={busy} />
                        {hostCode && <>
                            <Typography>{text.hostHelp}</Typography>
                            <Button onClick={() => void requestCode()} disabled={busy}>{text.requestCode}</Button>
                            <TextField label={text.code} type='password' autoComplete='off' value={code} onChange={event => setCode(event.target.value)} disabled={busy} />
                        </>}
                    </>}
                    {open && id && status?.connectorCleanup !== 1 && <ConnectorCredentialSettings workspace={id} />}
                    {failed && <Alert severity='error'>{text.failed}</Alert>}
                </Stack>
            </DialogContent>
            <DialogActions>
                <Button onClick={() => setOpen(false)}>{text.close}</Button>
                {!lookupOnly && stopped && <Button color='error' onClick={() => void submit()}
                    disabled={busy || confirmation !== 'ERASE' || (hostCode && !code)}>{terminal ? text.retry : text.open}</Button>}
            </DialogActions>
        </Dialog>
    </>;
};
