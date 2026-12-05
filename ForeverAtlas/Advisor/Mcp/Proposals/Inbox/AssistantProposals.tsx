// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { Alert, Box, Button, Paper, Stack, Typography } from '@mui/material';
import { Proposal, proposalInboxApi } from './proposalInboxApi';

type Inbox = Awaited<ReturnType<typeof proposalInboxApi.list>>;
const kindNames = ['mount', 'pet', 'appearance', 'achievement', 'exploration', 'other'];
const date = (time: number) => new Date(time).toLocaleString();

const Preview = ({ proposal }: { proposal: Proposal }) => {
    if (proposal.tool === 'propose_agenda_reminder') {
        const args = JSON.parse(proposal.arguments) as { text: string; dueAt: string };
        return <>
            <Typography variant='subtitle1'>Create an Agenda reminder</Typography>
            <Typography>Workspace reminder (not assigned to a character). Due: {args.dueAt} (UTC).</Typography>
            <Typography sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{args.text}</Typography>
        </>;
    }
    if (proposal.tool === 'propose_collection_goal') {
        const args = JSON.parse(proposal.arguments) as { kind: number; collectibleId: number; blockMinutes: number };
        return <>
            <Typography variant='subtitle1'>Track a manual collection goal</Typography>
            <Typography>Kind: {kindNames[args.kind]} ({args.kind}); collectible ID: {args.collectibleId}.</Typography>
            <Typography>Block: {args.blockMinutes} minutes. No shared run.</Typography>
        </>;
    }
    return <Typography>Unsupported action ({proposal.tool}).</Typography>;
};

const ProposalCard = ({ proposal, decided, enabled, busy, onDecide }: {
    proposal: Proposal;
    decided: boolean;
    enabled: boolean;
    busy: boolean;
    onDecide: (approve: boolean) => void;
}) => {
    const known = proposal.tool === 'propose_agenda_reminder' || proposal.tool === 'propose_collection_goal';
    return <Paper variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1}>
            <Preview proposal={proposal} />
            <Typography variant='body2' color='text.secondary'>Local MCP grant {proposal.clientGrantId} · Proposed {date(proposal.proposedAt)}</Typography>
            <details>
                <summary>Exact tool arguments</summary>
                <Box component='pre' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{proposal.arguments}</Box>
            </details>
            {decided ? <Typography>{proposal.decidedAt === null ? `Expired ${date(proposal.expiresAt)}` :
                `${proposal.approved ? 'Approved' : 'Rejected'} ${date(proposal.decidedAt)}`}</Typography> : <>
                <Typography variant='body2'>Expires {date(proposal.expiresAt)}</Typography>
                <Stack direction='row' spacing={1}>
                    <Button variant='outlined' disabled={busy || !enabled || !known} onClick={() => onDecide(true)}>Approve action</Button>
                    <Button disabled={busy} onClick={() => onDecide(false)}>Reject proposal</Button>
                </Stack>
            </>}
        </Stack>
    </Paper>;
};

export const AssistantProposals = ({ workspace }: { workspace: string }) => {
    const [inbox, setInbox] = useState<Inbox>();
    const [decided, setDecided] = useState(false);
    const [page, setPage] = useState(0);
    const [revision, setRevision] = useState(0);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState<string>();
    const [notice, setNotice] = useState<string>();
    const lifetime = useRef<AbortController | null>(null);

    useEffect(() => {
        const controller = new AbortController();
        lifetime.current = controller;
        return () => controller.abort();
    }, [workspace]);

    useEffect(() => {
        const controller = new AbortController();
        setLoading(true);
        void proposalInboxApi.list(workspace, decided, page, controller.signal).then(result => {
            if (!controller.signal.aborted) setInbox(result);
        }, failure => {
            if (!controller.signal.aborted) setError(failure instanceof Error ? failure.message : 'Could not load assistant proposals.');
        }).finally(() => { if (!controller.signal.aborted) setLoading(false); });
        return () => controller.abort();
    }, [workspace, decided, page, revision]);

    const update = async (save: (signal: AbortSignal) => Promise<Response>, success: string) => {
        if (!lifetime.current || saving || loading) return;
        const { signal } = lifetime.current;
        setSaving(true);
        setError(undefined);
        setNotice(undefined);
        try {
            await save(signal);
            if (!signal.aborted) setNotice(success);
        } catch (failure) {
            if (!signal.aborted) setError(failure instanceof Error ? failure.message : 'Could not save the change.');
        } finally {
            if (!signal.aborted) {
                setSaving(false);
                setLoading(true);
                setRevision(value => value + 1);
            }
        }
    };

    const changeView = (showDecided: boolean, nextPage: number) => {
        setInbox(undefined);
        setError(undefined);
        setNotice(undefined);
        setLoading(true);
        setDecided(showDecided);
        setPage(nextPage);
    };
    const busy = loading || saving;
    return <Stack spacing={1}>
        <Typography variant='h2'>Assistant proposals</Typography>
        <Typography>The authorized local MCP client can propose one Agenda reminder or manual collection goal at a time. Nothing is added until you approve that exact action here.</Typography>
        {inbox && <Stack direction='row' spacing={1} alignItems='center'>
            <Typography>MCP proposals are {inbox.enabled ? 'on' : 'off'} for this workspace.</Typography>
            <Button disabled={busy} onClick={() => void update(signal => proposalInboxApi.setEnabled(workspace, !inbox.enabled, signal),
                'The setting was saved. Refresh if the previous status is still shown.')}>{inbox.enabled ? 'Disable' : 'Enable'} MCP proposals</Button>
        </Stack>}
        <Stack direction='row' spacing={1}>
            <Button variant={decided ? 'text' : 'outlined'} disabled={busy || !decided} onClick={() => changeView(false, 0)}>Pending</Button>
            <Button variant={decided ? 'outlined' : 'text'} disabled={busy || decided} onClick={() => changeView(true, 0)}>Decided and expired</Button>
            <Button disabled={busy} onClick={() => { setError(undefined); setLoading(true); setRevision(value => value + 1); }}>Refresh</Button>
        </Stack>
        {error && <Alert severity='error'>{error}</Alert>}
        {notice && <Alert severity='success'>{notice}</Alert>}
        {loading && <Typography>Loading proposals…</Typography>}
        {!loading && inbox?.proposals.length === 0 && <Typography>No proposals on this page.</Typography>}
        {inbox?.proposals.map(proposal => <ProposalCard key={proposal.id} proposal={proposal} decided={decided} enabled={inbox.enabled} busy={busy}
            onDecide={approve => void update(signal => proposalInboxApi.decide(workspace, proposal.id, approve, signal),
                approve ? 'Action approved.' : 'Proposal rejected.')} />)}
        {(page > 0 || inbox?.hasMore) && <Stack direction='row' spacing={1}>
            <Button disabled={busy || page === 0} onClick={() => changeView(decided, page - 1)}>Previous</Button>
            <Button disabled={busy || !inbox?.hasMore} onClick={() => changeView(decided, page + 1)}>Next</Button>
        </Stack>}
    </Stack>;
};
