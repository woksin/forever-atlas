// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Accordion, AccordionDetails, AccordionSummary, Alert, Button, Chip, Paper, Stack, TextField, Typography } from '@mui/material';
import { advisorApi, advisorFailure, Answer, Evidence, Preview, Provider, ProviderKind } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DataClassOptions } from '../../Providers/Privacy/AdvisorPrivacy';
import { EvidenceDetails, EvidenceDrawer } from '../Evidence/EvidenceDrawer';

type Turn = { id: string; question: string; result: Answer };
type Phase = 'ready' | 'previewing' | 'asking';

const ProviderNotice = ({ provider }: { provider: Provider }) => {
    const { chat: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    if (provider.local) return <Alert severity='info'>{format.fill(text.localNotice, { host: provider.host })}</Alert>;
    const policy = provider.kind === ProviderKind.Anthropic ? 'https://www.anthropic.com/legal/privacy' :
        provider.host === 'api.openai.com' ? 'https://openai.com/policies/privacy-policy/' : undefined;
    return <Alert severity='warning'>{format.fill(text.externalNotice, { host: provider.host })}{' '}
        {policy ? <a href={policy} target='_blank' rel='noreferrer'>{text.privacyPolicy}</a> : text.checkPolicy}
    </Alert>;
};

const AnswerCard = ({ turn, onEvidence }: { turn: Turn; onEvidence: (item: Evidence) => void }) => {
    const { chat: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    return <Paper variant='outlined' sx={{ p: 2 }}>
    <Stack spacing={1}>
        <Typography sx={{ overflowWrap: 'anywhere' }} fontWeight='bold'>{turn.question}</Typography>
        <Typography variant='caption' color='text.secondary'>{text.interpretation}</Typography>
        <Typography sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{turn.result.answer}</Typography>
        {turn.result.unsupported && <Alert severity='warning'>{text.unsupported}
            {turn.result.discardedCitations > 0 && format.fill(text.discarded, { count: turn.result.discardedCitations })}</Alert>}
        {turn.result.assumptions.length > 0 && <Typography sx={{ overflowWrap: 'anywhere' }}>{format.fill(text.assumptions, { items: turn.result.assumptions.join(' · ') })}</Typography>}
        {turn.result.uncertainties.length > 0 && <Typography sx={{ overflowWrap: 'anywhere' }}>{format.fill(text.uncertainties, { items: turn.result.uncertainties.join(' · ') })}</Typography>}
        <Stack direction='row' spacing={1} useFlexGap flexWrap='wrap'>
            {turn.result.evidence.map(item => <Chip key={item.id} label={format.fill(text.evidenceChip, { id: item.id })} onClick={() => onEvidence(item)} />)}
        </Stack>
    </Stack>
</Paper>;
};

export const AdvisorChat = ({ workspace, allowed, setupBusy }: { workspace: string; allowed: number; setupBusy: boolean }) => {
    const { chat: text, failures } = useTranslation(advisorText);
    const format = useMessageFormat();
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
        catch (error) { if (!controller.signal.aborted) setMessage(advisorFailure(error, failure, failures)); }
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
        }, text.previewFailed);
    };

    const send = () => {
        if (!preview) return;
        void execute('asking', async signal => {
            setPreview(undefined);
            const result = await advisorApi.ask(workspace, preview.id, signal);
            setTurns(previous => [...previous.slice(-7), { id: preview.id, question: preview.question, result }]);
            setQuestion('');
        }, text.askFailed);
    };

    const busy = setupBusy || phase !== 'ready';
    const editing = !busy && !preview;
    return <Stack spacing={2}>
        <Typography variant='h2'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        {!allowed && <Alert severity='info'>{text.needClass}</Alert>}
        {turns.length > 0 && <Button sx={{ alignSelf: 'start' }} onClick={() => { setTurns([]); setCited(undefined); }}>{text.clear}</Button>}
        {turns.map(turn => <AnswerCard key={turn.id} turn={turn} onEvidence={setCited} />)}
        <Stack component='form' spacing={1} onSubmit={prepare}>
            <TextField label={text.question} value={question} onChange={event => setQuestion(event.target.value)} disabled={!editing || !allowed}
                multiline minRows={3} slotProps={{ htmlInput: { maxLength: 2000 } }} />
            <DataClassOptions offered={allowed} selected={mask} disabled={!editing} onSelect={setMask} />
            <Button type='submit' variant='outlined' sx={{ alignSelf: 'start' }} disabled={!editing || !question.trim() || !mask}>{text.preview}</Button>
        </Stack>
        {phase !== 'ready' && <Alert severity='info' action={<Button onClick={() => run.current?.abort()}>{text.cancel}</Button>}>
            {phase === 'asking' ? text.waiting : text.reading}
        </Alert>}
        {message && <Alert severity='error'>{message}</Alert>}
        {preview && <Paper variant='outlined' sx={{ p: 2 }}>
            <Stack spacing={2}>
                <Typography variant='h3'>{text.review}</Typography>
                <ProviderNotice provider={preview.provider} />
                <Typography sx={{ overflowWrap: 'anywhere' }}>{preview.question}</Typography>
                <Typography color='text.secondary'>{format.fill(text.previewNote, { time: format.time(preview.expiresAt) })}</Typography>
                {preview.evidence.map(item => <Accordion key={item.id} disableGutters>
                    <AccordionSummary>{item.tool}</AccordionSummary>
                    <AccordionDetails><EvidenceDetails item={item} /></AccordionDetails>
                </Accordion>)}
                <Stack direction='row' spacing={1}>
                    <Button variant='contained' disabled={busy} onClick={send}>{text.consent}</Button>
                    <Button disabled={busy} onClick={() => setPreview(undefined)}>{text.back}</Button>
                </Stack>
            </Stack>
        </Paper>}
        <EvidenceDrawer item={cited} onClose={() => setCited(undefined)} />
    </Stack>;
};
