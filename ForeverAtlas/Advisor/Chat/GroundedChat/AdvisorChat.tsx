// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useRef, useState } from 'react';
import { Accordion, AccordionDetails, AccordionSummary, Alert, Button, Chip, Paper, Stack, TextField, Typography } from '@mui/material';
import { advisorApi, advisorFailure, Answer, Evidence, Preview, Provider, ProviderKind } from '../../advisorApi';
import { DataClassOptions } from '../../Providers/Privacy/AdvisorPrivacy';
import { EvidenceDetails, EvidenceDrawer } from '../Evidence/EvidenceDrawer';

type Turn = { id: string; question: string; result: Answer };
type Phase = 'ready' | 'previewing' | 'asking';

const ProviderNotice = ({ provider }: { provider: Provider }) => {
    if (provider.local) return <Alert severity='info'>The app sends this only to {provider.host} over loopback. Use local inference with Ollama cloud features disabled (OLLAMA_NO_CLOUD=1).</Alert>;
    const policy = provider.kind === ProviderKind.Anthropic ? 'https://www.anthropic.com/legal/privacy' :
        provider.host === 'api.openai.com' ? 'https://openai.com/policies/privacy-policy/' : undefined;
    return <Alert severity='warning'>This sends the question and listed observations to {provider.host}. The provider may retain them.{' '}
        {policy ? <a href={policy} target='_blank' rel='noreferrer'>Provider privacy policy</a> : 'Check your provider’s privacy and retention policy before sending.'}
    </Alert>;
};

const AnswerCard = ({ turn, onEvidence }: { turn: Turn; onEvidence: (item: Evidence) => void }) => <Paper variant='outlined' sx={{ p: 2 }}>
    <Stack spacing={1}>
        <Typography sx={{ overflowWrap: 'anywhere' }} fontWeight='bold'>{turn.question}</Typography>
        <Typography variant='caption' color='text.secondary'>AI interpretation · verify against the cited observations</Typography>
        <Typography sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{turn.result.answer}</Typography>
        {turn.result.unsupported && <Alert severity='warning'>Some or all of this answer could not be grounded in the provided observations.
            {turn.result.discardedCitations > 0 && ` Unrecognized citations: ${turn.result.discardedCitations}.`}</Alert>}
        {turn.result.assumptions.length > 0 && <Typography sx={{ overflowWrap: 'anywhere' }}>Assumptions: {turn.result.assumptions.join(' · ')}</Typography>}
        {turn.result.uncertainties.length > 0 && <Typography sx={{ overflowWrap: 'anywhere' }}>Uncertainties: {turn.result.uncertainties.join(' · ')}</Typography>}
        <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap'>
            {turn.result.evidence.map(item => <Chip key={item.id} label={`Evidence: ${item.id}`} onClick={() => onEvidence(item)} />)}
        </Stack>
    </Stack>
</Paper>;

export const AdvisorChat = ({ workspace, allowed, setupBusy }: { workspace: string; allowed: number; setupBusy: boolean }) => {
    const [question, setQuestion] = useState('');
    const [mask, setMask] = useState(0);
    const [phase, setPhase] = useState<Phase>('ready');
    const [preview, setPreview] = useState<Preview>();
    const [turns, setTurns] = useState<Turn[]>([]);
    const [cited, setCited] = useState<Evidence>();
    const [message, setMessage] = useState<string>();
    const run = useRef<AbortController | null>(null);
    useEffect(() => () => run.current?.abort(), []);

    const execute = async (next: Phase, operation: (signal: AbortSignal) => Promise<void>, failure: string) => {
        if (run.current) return;
        const controller = new AbortController();
        run.current = controller;
        setPhase(next);
        setMessage(undefined);
        try { await operation(controller.signal); }
        catch (error) { if (!controller.signal.aborted) setMessage(advisorFailure(error, failure)); }
        finally {
            if (run.current === controller) {
                run.current = null;
                setPhase('ready');
            }
        }
    };

    const prepare = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        void execute('previewing', async signal => {
            setPreview(await advisorApi.preview(workspace, question.trim(), mask, signal));
        }, 'Could not prepare a preview. No question was sent to the provider.');
    };

    const send = () => {
        if (!preview) return;
        void execute('asking', async signal => {
            setPreview(undefined);
            const result = await advisorApi.ask(workspace, preview.id, signal);
            setTurns(previous => [...previous.slice(-7), { id: preview.id, question: preview.question, result }]);
            setQuestion('');
        }, 'The provider did not return a usable answer. The deterministic Today view is still available.');
    };

    const busy = setupBusy || phase !== 'ready';
    const editing = !busy && !preview;
    return <Stack spacing={2}>
        <Typography variant='h2'>Ask about this workspace</Typography>
        <Typography color='text.secondary'>Each question is independent. This tab holds the latest answers until you leave or clear them. Do not enter passwords or private information.</Typography>
        {!allowed && <Alert severity='info'>Save at least one permitted data class in provider setup to prepare an evidence preview.</Alert>}
        {turns.length > 0 && <Button sx={{ alignSelf: 'start' }} onClick={() => { setTurns([]); setCited(undefined); }}>Clear answers</Button>}
        {turns.map(turn => <AnswerCard key={turn.id} turn={turn} onEvidence={setCited} />)}
        <Stack component='form' spacing={1} onSubmit={prepare}>
            <TextField label='Question' value={question} onChange={event => setQuestion(event.target.value)} disabled={!editing || !allowed}
                multiline minRows={3} slotProps={{ htmlInput: { maxLength: 2000 } }} />
            <DataClassOptions offered={allowed} selected={mask} disabled={!editing} onSelect={setMask} />
            <Button type='submit' variant='outlined' sx={{ alignSelf: 'start' }} disabled={!editing || !question.trim() || !mask}>Preview what will be sent</Button>
        </Stack>
        {phase !== 'ready' && <Alert severity='info' action={<Button onClick={() => run.current?.abort()}>Cancel</Button>}>
            {phase === 'asking' ? 'Waiting for the provider… Cancellation does not retract data already sent.' : 'Reading scoped observations…'}
        </Alert>}
        {message && <Alert severity='error'>{message}</Alert>}
        {preview && <Paper variant='outlined' sx={{ p: 2 }}>
            <Stack spacing={2}>
                <Typography variant='h3'>Review this request</Typography>
                <ProviderNotice provider={preview.provider} />
                <Typography sx={{ overflowWrap: 'anywhere' }}>{preview.question}</Typography>
                <Typography color='text.secondary'>Your question and the observations below are sent with the advisor instructions. This preview can be used once and expires at {new Date(preview.expiresAt).toLocaleTimeString()}.</Typography>
                {preview.evidence.map(item => <Accordion key={item.id} disableGutters>
                    <AccordionSummary>{item.tool}</AccordionSummary>
                    <AccordionDetails><EvidenceDetails item={item} /></AccordionDetails>
                </Accordion>)}
                <Stack direction='row' spacing={1}>
                    <Button variant='contained' disabled={busy} onClick={send}>Consent and send</Button>
                    <Button disabled={busy} onClick={() => setPreview(undefined)}>Back</Button>
                </Stack>
            </Stack>
        </Paper>}
        <EvidenceDrawer item={cited} onClose={() => setCited(undefined)} />
    </Stack>;
};
