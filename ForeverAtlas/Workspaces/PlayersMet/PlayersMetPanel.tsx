// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { Alert, Box, Button, Dialog, DialogActions, DialogTitle, Paper, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { playersMetText } from './playersMetText';

type Encounter = { name: string; realm: string; class?: string; level?: number; place?: string; joinedAt: number; leftAt?: number };
type History = { enabled: boolean; rows: { id: number; encounter: Encounter }[] };
type Removal = { kind: 'disable' | 'all' } | { kind: 'person'; id: number };
const pageSize = 100;

export const PlayersMetPanel = ({ workspaceId }: { workspaceId?: string }) => {
    const text = useTranslation(playersMetText);
    const format = useMessageFormat();
    const confirmTitleId = useId();
    const [history, setHistory] = useState<History>();
    const [page, setPage] = useState(0);
    const [refresh, setRefresh] = useState(0);
    const [pending, setPending] = useState<Removal>();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const [unavailable, setUnavailable] = useState(!workspaceId);
    const url = workspaceId ? `/api/workspaces/${encodeURIComponent(workspaceId)}/players-met` : undefined;
    useEffect(() => {
        if (!url) return;
        const abort = new AbortController();
        setHistory(undefined);
        void (async () => {
            try {
                const result = await fetch(`${url}?page=${page}`, { signal: abort.signal, cache: 'no-store', redirect: 'error' });
                if (result.status === 404 && !abort.signal.aborted) { setUnavailable(true); return; }
                if (!result.ok) throw new Error();
                const data: History = await result.json();
                if (!abort.signal.aborted) setHistory(data);
            } catch {
                if (!abort.signal.aborted) setFailed(true);
            }
        })();
        return () => abort.abort();
    }, [url, page, refresh]);

    const change = async (action: 'enable' | Removal) => {
        if (!url || busy) return;
        setBusy(true);
        setFailed(false);
        const method = action === 'enable' || action.kind === 'disable' ? 'POST' : 'DELETE';
        const suffix = action === 'enable' ? '/enable' : action.kind === 'disable' ? '/disable' : action.kind === 'person' ? `/${action.id}` : '';
        try {
            const result = await fetch(url + suffix, { method, cache: 'no-store', redirect: 'error' });
            if (!result.ok) setFailed(true);
        } catch { setFailed(true); }
        finally {
            setHistory(undefined);
            setPage(0);
            setRefresh(value => value + 1);
            setPending(undefined);
            setBusy(false);
        }
    };

    const time = (seconds: number) => new Date(seconds * 1000).toLocaleString(format.locale);
    return <>
        <Typography color='text.secondary'>{text.notice}</Typography>
        {unavailable ? <Typography color='text.secondary'>{text.unavailable}</Typography> : <>
            {failed && <Alert severity='error'>{text.error}</Alert>}
            {!history && !failed && <Typography role='status'>{text.loading}</Typography>}
            {history && !history.enabled && <Box><Button variant='outlined' disabled={busy} onClick={() => void change('enable')}>{text.enable}</Button></Box>}
            {history?.enabled && <>
                <Typography color='text.secondary'>{text.addon}</Typography>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                    <Button color='error' disabled={busy} onClick={() => setPending({ kind: 'disable' })}>{text.disable}</Button>
                    <Button disabled={busy} onClick={() => setPending({ kind: 'all' })}>{text.forgetAll}</Button>
                </Box>
                {history.rows.length === 0 && <Typography>{text.empty}</Typography>}
                {history.rows.slice(0, pageSize).map(({ id, encounter: row }) => <Paper key={id} variant='outlined' sx={{ p: 1.5 }}>
                    <Typography fontWeight='bold'>{row.name}-{row.realm}</Typography>
                    <Typography color='text.secondary'>
                        {[row.class, row.level == null ? undefined : format.fill(text.level, { level: row.level }), row.place,
                            format.fill(text.joined, { time: time(row.joinedAt) }), row.leftAt == null ? undefined : format.fill(text.left, { time: time(row.leftAt) })]
                            .filter(Boolean).join(' · ')}
                    </Typography>
                    <Button disabled={busy} onClick={() => setPending({ kind: 'person', id })}>{text.forgetPerson}</Button>
                </Paper>)}
                {(page > 0 || history.rows.length > pageSize) && <Box>
                    <Button disabled={busy || page === 0} onClick={() => setPage(value => value - 1)}>{text.previous}</Button>
                    <Button disabled={busy || history.rows.length <= pageSize} onClick={() => setPage(value => value + 1)}>{text.next}</Button>
                </Box>}
            </>}
            <Dialog open={pending !== undefined} onClose={() => !busy && setPending(undefined)} aria-labelledby={confirmTitleId}>
                <DialogTitle id={confirmTitleId}>{pending?.kind === 'disable' ? text.confirmDisable : pending?.kind === 'person' ? text.confirmPerson : text.confirmAll}</DialogTitle>
                <DialogActions>
                    <Button disabled={busy} onClick={() => setPending(undefined)}>{text.cancel}</Button>
                    <Button color='error' disabled={busy || !pending} onClick={() => pending && void change(pending)}>{text.confirm}</Button>
                </DialogActions>
            </Dialog>
        </>}
    </>;
};
