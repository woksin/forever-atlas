// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Proposal, ProposalRequestError, proposalInboxApi } from './proposalInboxApi';
import { advisorText } from '../../../advisorText';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import '../../../advisor.css';

type Inbox = Awaited<ReturnType<typeof proposalInboxApi.list>>;
const kindNames = ['mount', 'pet', 'appearance', 'achievement', 'exploration', 'other'];

const Preview = ({ proposal }: { proposal: Proposal }) => {
    const { proposals: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    if (proposal.tool === 'propose_agenda_reminder') {
        const args = JSON.parse(proposal.arguments) as { text: string; dueAt: string };
        return <>
            <h4 className='advisor-subheading'>{text.createReminder}</h4>
            <p className='advisor-text'>{format.fill(text.reminderBody, { due: args.dueAt })}</p>
            <p className='advisor-text advisor-text--multiline'>{args.text}</p>
        </>;
    }
    if (proposal.tool === 'propose_collection_goal') {
        const args = JSON.parse(proposal.arguments) as { kind: number; collectibleId: number; blockMinutes: number };
        return <>
            <h4 className='advisor-subheading'>{text.trackGoal}</h4>
            <p className='advisor-text'>{format.fill(text.goalKind, { name: kindNames[args.kind], kind: args.kind, id: args.collectibleId })}</p>
            <p className='advisor-text'>{format.fill(text.goalBlock, { minutes: args.blockMinutes })}</p>
        </>;
    }
    return <p className='advisor-text'>{format.fill(text.unsupported, { tool: proposal.tool })}</p>;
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
    return <Surface as='article' className='advisor-card advisor-card--compact'>
        <Preview proposal={proposal} />
        <p className='advisor-text advisor-text--small advisor-text--secondary'>{format.fill(text.grant, { grant: proposal.clientGrantId, at: date(proposal.proposedAt) })}</p>
        <details>
            <summary>{text.exactArguments}</summary>
            <pre className='advisor-pre'>{proposal.arguments}</pre>
        </details>
        {decided ? <p className='advisor-text'>{proposal.decidedAt === null ? format.fill(text.expired, { at: date(proposal.expiresAt) }) :
            format.fill(proposal.approved ? text.decidedApproved : text.decidedRejected, { at: date(proposal.decidedAt) })}</p> : <>
            <p className='advisor-text advisor-text--small'>{format.fill(text.expires, { at: date(proposal.expiresAt) })}</p>
            <div className='advisor-row'>
                <Button variant='outline' disabled={busy || !enabled || !known} onClick={() => onDecide(true)}>{text.approve}</Button>
                <Button variant='ghost' disabled={busy} onClick={() => onDecide(false)}>{text.reject}</Button>
            </div>
        </>}
    </Surface>;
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
    return <div className='advisor-stack'>
        <h2 className='advisor-heading'>{text.title}</h2>
        <p className='advisor-text'>{text.intro}</p>
        {inbox && <div className='advisor-row'>
            <p className='advisor-text'>{inbox.enabled ? text.enabled : text.disabled}</p>
            <Button variant='ghost' disabled={busy} onClick={() => void update(signal => proposalInboxApi.setEnabled(workspace, !inbox.enabled, signal),
                text.settingSaved)}>{inbox.enabled ? text.disable : text.enable}</Button>
        </div>}
        <div className='advisor-row'>
            <Button variant={decided ? 'ghost' : 'outline'} disabled={busy || !decided} onClick={() => changeView(false, 0)}>{text.pending}</Button>
            <Button variant={decided ? 'outline' : 'ghost'} disabled={busy || decided} onClick={() => changeView(true, 0)}>{text.decidedView}</Button>
            <Button variant='ghost' disabled={busy} onClick={() => { setError(undefined); setLoading(true); setRevision(value => value + 1); }}>{text.refresh}</Button>
        </div>
        {error && <Message severity='error' text={error} />}
        {notice && <div role='alert'><Message severity='success' text={notice} live={false} /></div>}
        {loading && <p className='advisor-text'>{text.loading}</p>}
        {!loading && inbox?.proposals.length === 0 && <p className='advisor-text'>{text.empty}</p>}
        {inbox?.proposals.map(proposal => <ProposalCard key={proposal.id} proposal={proposal} decided={decided} enabled={inbox.enabled} busy={busy}
            onDecide={approve => void update(signal => proposalInboxApi.decide(workspace, proposal, approve, signal),
                approve ? text.approved : text.rejected)} />)}
        {(page > 0 || inbox?.hasMore) && <div className='advisor-row'>
            <Button variant='ghost' disabled={busy || page === 0} onClick={() => changeView(decided, page - 1)}>{text.previous}</Button>
            <Button variant='ghost' disabled={busy || !inbox?.hasMore} onClick={() => changeView(decided, page + 1)}>{text.next}</Button>
        </div>}
    </div>;
};
