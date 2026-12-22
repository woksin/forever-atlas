import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons } from '@cratis/arc.react/dialogs';
import { Button } from '@cratis/components/Common';
import { Dialog, DialogInitialFocus } from '@cratis/components/Dialogs';
import { Message } from '@cratis/components/Display';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { hasDirectLoopbackSession, hasHostCodeSession } from '../../../Security/localSession';
import { workspacesText } from '../../workspacesText';
import { ConnectorCredentialSettings } from './ConnectorCredentialSettings';
import './WorkspaceErasure.css';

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
let lastDeletedWorkspace: string | undefined;

export const rememberDeletedWorkspace = (id: string) => {
    lastDeletedWorkspace = id;
    try { sessionStorage.setItem(marker, id); } catch { /* Keep the marker in this tab's memory. */ }
};

export const recentlyDeletedWorkspace = () => {
    if (lastDeletedWorkspace) return lastDeletedWorkspace;
    try { return sessionStorage.getItem(marker); } catch { return null; }
};

const localRead = { headers: { 'X-Forever-Atlas-Request': '1' }, referrerPolicy: 'origin', credentials: 'same-origin', cache: 'no-store' } as const;

export const WorkspaceErasure = ({ id }: { id?: string }) => {
    const { erasure: text } = useTranslation(workspacesText);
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

    const canErase = !lookupOnly && stopped;
    const confirmed = confirmation === 'ERASE' && !(hostCode && !code);

    return <>
        <Button variant='outline' tone={lookupOnly ? 'accent' : 'critical'} onClick={start}>{title}</Button>
        <Dialog title={title} visible={open} width='min(600px, 100vw)' isBusy={busy}
            buttons={canErase ? DialogButtons.OkCancel : DialogButtons.Ok}
            okLabel={canErase ? (terminal ? text.retry : text.open) : text.close} cancelLabel={text.close}
            initialFocus={DialogInitialFocus.Cancel} isValid={!canErase || confirmed}
            pt={canErase ? { confirm: { className: 'workspace-erasure__confirm' } } : undefined}
            onCancel={() => { setOpen(false); return true; }}
            onConfirm={() => {
                if (!canErase) { setOpen(false); return true; }
                void submit();
                return false;
            }}>
            <div className='workspace-erasure'>
                {lookupOnly ? <LabeledTextInput label={text.connectorWorkspace} value={workspaceInput} onChange={value => {
                    setStatus(null);
                    setWorkspaceInput(value);
                }} /> : <div role='alert'><Message severity='warn' text={text.warning} live={false} /></div>}
                {status && <p aria-live='polite'>{text.stages[status.stage] ?? text.failed}</p>}
                {!lookupOnly && status?.stage === 5 && <>
                    <h4>{text.erased}</h4>
                    <p>{text.sources}: {status.redactedSourceCount} / {status.sourceCount}</p>
                    <h4>{text.pending}</h4>
                </>}
                {showConnectorStatus && <>
                    <p aria-live='polite'>{status?.connectorCleanup === 1 ? text.connectorDone : status ? text.connectorPending : text.connectorNotVerified}</p>
                    {direct && status?.connectorCleanup === 1 && status.erasureId && <>
                        <p>{text.connectorFinish}</p>
                        <code>{`Connector finish-erasure-cleanup ${status.erasureId}`}</code>
                    </>}
                    {!!status?.connectorFilesSkipped && <p>{text.connectorSkipped}: {status.connectorFilesSkipped}</p>}
                    {!!status?.residuals.ConnectorCredentialDigest && <div role='alert'><Message severity='warn' text={text.connectorDigestPending} live={false} /></div>}
                </>}
                {!lookupOnly && status?.stage === 5 && <>
                    <h4>{text.retained}</h4>
                    <ul>{Object.keys(status.residuals).filter(category => category !== 'ConnectorCredentialDigest' && (category !== 'ConnectorFiles' || status.connectorCleanup !== 1 || status.connectorFilesSkipped > 0)).map(category => <li key={category}>{text.residuals[category as keyof typeof text.residuals] ?? text.unverified}</li>)}</ul>
                    <h4>{text.manual}</h4>
                    <p>{text.manualSteps}</p>
                </>}
                {canErase && <>
                    <LabeledTextInput label={text.confirmation} value={confirmation} onChange={setConfirmation} disabled={busy} />
                    {hostCode && <>
                        <p>{text.hostHelp}</p>
                        <div><Button variant='ghost' onClick={() => void requestCode()} disabled={busy}>{text.requestCode}</Button></div>
                        <LabeledTextInput label={text.code} type='password' autoComplete='off' value={code} onChange={setCode} disabled={busy} />
                    </>}
                </>}
                {open && id && status?.connectorCleanup !== 1 && <ConnectorCredentialSettings workspace={id} />}
                {failed && <Message severity='error' text={text.failed} />}
            </div>
        </Dialog>
    </>;
};
