// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Paper, Stack, Typography } from '@mui/material';
import { Proposal, ProposalRequestError, proposalInboxApi } from './proposalInboxApi';
import { advisorText } from '../../../advisorText';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';

type Inbox = Awaited<ReturnType<typeof proposalInboxApi.list>>;
const kindNames = ['mount', 'pet', 'appearance', 'achievement', 'exploration', 'other'];

const Preview = ({ proposal }: { proposal: Proposal }) => {
    const { proposals: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    if (proposal.tool === 'propose_agenda_reminder') {
        const args = JSON.parse(proposal.arguments) as { text: string; dueAt: string };
        return <>
            <Typography variant='subtitle1'>{text.createReminder}</Typography>
            <Typography>{format.fill(text.reminderBody, { due: args.dueAt })}</Typography>
            <Typography sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{args.text}</Typography>
        </>;
    }
    if (proposal.tool === 'propose_collection_goal') {
        const args = JSON.parse(proposal.arguments) as { kind: number; collectibleId: number; blockMinutes: number };
        return <>
            <Typography variant='subtitle1'>{text.trackGoal}</Typography>
            <Typography>{format.fill(text.goalKind, { name: kindNames[args.kind], kind: args.kind, id: args.collectibleId })}</Typography>
            <Typography>{format.fill(text.goalBlock, { minutes: args.blockMinutes })}</Typography>
        </>;
    }
    return <Typography>{format.fill(text.unsupported, { tool: proposal.tool })}</Typography>;
};

const ProposalCard = ({ proposal, decided, enabled, busy, onDecide }: {
    proposal: Proposal;
    decided: boolean;
    enabled: boolean;
    busy: boolean;
    onDecide: (approve: boolean) => void;
}) => {
    const { proposals: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    const date = (time: number) => format.dateTime(new Date(time));
    const known = proposal.tool === 'propose_agenda_reminder' || proposal.tool === 'propose_collection_goal';
    return <Paper variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={1}>
            <Preview proposal={proposal} />
            <Typography variant='body2' color='text.secondary'>{format.fill(text.grant, { grant: proposal.clientGrantId, at: date(proposal.proposedAt) })}</Typography>
            <details>
                <summary>{text.exactArguments}</summary>
                <Box component='pre' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{proposal.arguments}</Box>
            </details>
            {decided ? <Typography>{proposal.decidedAt === null ? format.fill(text.expired, { at: date(proposal.expiresAt) }) :
                format.fill(proposal.approved ? text.decidedApproved : text.decidedRejected, { at: date(proposal.decidedAt) })}</Typography> : <>
                <Typography variant='body2'>{format.fill(text.expires, { at: date(proposal.expiresAt) })}</Typography>
                <Stack direction='row' spacing={1}>
                    <Button variant='outlined' disabled={busy || !enabled || !known} onClick={() => onDecide(true)}>{text.approve}</Button>
                    <Button disabled={busy} onClick={() => onDecide(false)}>{text.reject}</Button>
                </Stack>
            </>}
        </Stack>
    </Paper>;
};

export const AssistantProposals = ({ workspace }: { workspace: string }) => {
    const { proposals: text } = useTranslation(advisorText);
    const failureMessage = (failure: unknown, fallback: string) => {
        if (failure instanceof ProposalRequestError) {
            if (failure.status === 403) return text.errorLoopback;
            if (failure.status === 409) return text.errorRejected;
            return text.errorRequest;
        }
        return failure instanceof Error ? failure.message : fallback;
    };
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
            if (!controller.signal.aborted) setError(failureMessage(failure, text.loadFailed));
        }).finally(() => { if (!controller.signal.aborted) setLoading(false); });
        return () => controller.abort();
    }, [workspace, decided, page, revision]); // eslint-disable-line react-hooks/exhaustive-deps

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
            if (!signal.aborted) setError(failureMessage(failure, text.saveFailed));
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
        <Typography variant='h2'>{text.title}</Typography>
        <Typography>{text.intro}</Typography>
        {inbox && <Stack direction='row' spacing={1} alignItems='center'>
            <Typography>{inbox.enabled ? text.enabled : text.disabled}</Typography>
            <Button disabled={busy} onClick={() => void update(signal => proposalInboxApi.setEnabled(workspace, !inbox.enabled, signal),
                text.settingSaved)}>{inbox.enabled ? text.disable : text.enable}</Button>
        </Stack>}
        <Stack direction='row' spacing={1}>
            <Button variant={decided ? 'text' : 'outlined'} disabled={busy || !decided} onClick={() => changeView(false, 0)}>{text.pending}</Button>
            <Button variant={decided ? 'outlined' : 'text'} disabled={busy || decided} onClick={() => changeView(true, 0)}>{text.decidedView}</Button>
            <Button disabled={busy} onClick={() => { setError(undefined); setLoading(true); setRevision(value => value + 1); }}>{text.refresh}</Button>
        </Stack>
        {error && <Alert severity='error'>{error}</Alert>}
        {notice && <Alert severity='success'>{notice}</Alert>}
        {loading && <Typography>{text.loading}</Typography>}
        {!loading && inbox?.proposals.length === 0 && <Typography>{text.empty}</Typography>}
        {inbox?.proposals.map(proposal => <ProposalCard key={proposal.id} proposal={proposal} decided={decided} enabled={inbox.enabled} busy={busy}
            onDecide={approve => void update(signal => proposalInboxApi.decide(workspace, proposal.id, approve, signal),
                approve ? text.approved : text.rejected)} />)}
        {(page > 0 || inbox?.hasMore) && <Stack direction='row' spacing={1}>
            <Button disabled={busy || page === 0} onClick={() => changeView(decided, page - 1)}>{text.previous}</Button>
            <Button disabled={busy || !inbox?.hasMore} onClick={() => changeView(decided, page + 1)}>{text.next}</Button>
        </Stack>}
    </Stack>;
};
