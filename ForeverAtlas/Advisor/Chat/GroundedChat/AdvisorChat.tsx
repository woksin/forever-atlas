// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Accordion, AccordionDetails, AccordionSummary, Alert, Button, Checkbox, FormControlLabel, Paper, Stack, TextField, Typography } from '@mui/material';
import { advisorApi, advisorFailure, Answer, Evidence, Preview, Provider } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { providerPolicy } from '../../Providers/providerPolicy';
import { DataClassOptions } from '../../Providers/Privacy/AdvisorPrivacy';
import { EvidenceDetails, EvidenceDrawer } from '../Evidence/EvidenceDrawer';
import { AnswerCard } from './AnswerCard';

type SendDisclosure = Pick<Preview, 'id' | 'question' | 'provider' | 'providerInput'>;
type Turn = { disclosure: SendDisclosure; result: Answer };
type Phase = 'ready' | 'previewing' | 'asking';

const ProviderNotice = ({ provider }: { provider: Provider }) => {
    const { chat: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    if (provider.local) return <Alert severity='info'>{format.fill(text.localNotice, { host: provider.host })}</Alert>;
    const policy = providerPolicy(provider);
    return <Alert severity='warning'>{format.fill(text.externalNotice, { host: provider.host })}{' '}
        {policy ? <a href={policy} target='_blank' rel='noreferrer'>{text.privacyPolicy}</a> : text.checkPolicy}
    </Alert>;
};

const ProviderInput = ({ input, label }: { input: string; label: string }) => <details>
    <summary>{label}</summary>
    <Typography component='pre' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{input}</Typography>
</details>;

export const AdvisorChat = ({ workspace, allowed, provider, remainingToday, onSaved }: {
    workspace: string; allowed: number; provider: Provider; remainingToday: number; onSaved: () => void;
}) => {
    const { chat: text, failures } = useTranslation(advisorText);
    const format = useMessageFormat();
    const [remaining, setRemaining] = useState(remainingToday);
    const [question, setQuestion] = useState('');
    const [mask, setMask] = useState(0);
    const [phase, setPhase] = useState<Phase>('ready');
    const [preview, setPreview] = useState<Preview>();
    const [saveConversation, setSaveConversation] = useState(false);
    const [turns, setTurns] = useState<Turn[]>([]);
    const [uncertain, setUncertain] = useState<SendDisclosure>();
    const [cited, setCited] = useState<Evidence>();
    const [message, setMessage] = useState<string>();
    const run = useRef<AbortController | null>(null);
    const budgetRefresh = useRef<AbortController | null>(null);
    useEffect(() => () => {
        run.current?.abort();
        run.current = null;
        budgetRefresh.current?.abort();
    }, []);

    const refreshBudget = () => {
        budgetRefresh.current?.abort();
        const controller = new AbortController();
        budgetRefresh.current = controller;
        void advisorApi.status(workspace, controller.signal).then(status => {
            if (!controller.signal.aborted) setRemaining(status.remainingToday);
        }, () => { /* Keep the last server count if the refresh is unavailable. */ });
    };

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
                if (next === 'asking') refreshBudget();
                run.current = null;
                setPhase('ready');
            }
        }
    };

    const prepare = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        void execute('previewing', async signal => {
            setSaveConversation(false);
            setPreview(await advisorApi.preview(workspace, question.trim(), mask, signal));
        }, text.previewFailed);
    };

    const send = () => {
        if (!preview) return;
        void execute('asking', async signal => {
            setPreview(undefined);
            const { id, question: reviewedQuestion, provider: destination, providerInput } = preview;
            const disclosure = { id, question: reviewedQuestion, provider: destination, providerInput };
            setUncertain(disclosure);
            const result = await advisorApi.ask(workspace, id, saveConversation, signal);
            if (signal.aborted) return;
            if (result.conversationSaved) onSaved();
            setUncertain(undefined);
            setTurns(previous => [...previous.slice(-7), { disclosure, result }]);
            setQuestion('');
        }, text.askFailed);
    };

    const busy = phase !== 'ready';
    const aliases = Object.entries(Object.assign({}, ...(preview?.evidence.map(item => item.localAliases ?? {}) ?? [])) as Record<string, string>);
    const editing = !busy && !preview;
    return <Stack spacing={2}>
        <Typography variant='h2'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <Typography variant='caption' color='text.secondary'>{format.fill(text.remaining, { count: remaining })}</Typography>
        {!provider.local && <Alert severity='info'>{format.fill(text.externalNotice, { host: provider.host })}</Alert>}
        {!allowed && <Alert severity='info'>{text.needClass}</Alert>}
        {(turns.length > 0 || uncertain) && <Button sx={{ alignSelf: 'start' }} onClick={() => { setTurns([]); setUncertain(undefined); setCited(undefined); }}>{text.clear}</Button>}
        {turns.map(turn => <Stack spacing={1} key={turn.disclosure.id}>
            <AnswerCard question={turn.disclosure.question} result={turn.result} onEvidence={setCited} />
            <ProviderInput input={turn.disclosure.providerInput} label={format.fill(text.sentInput, { host: turn.disclosure.provider.host })} />
            {turn.result.conversationSaved === true && <Alert severity='success'>{text.savedConversation}</Alert>}
            {turn.result.conversationSaved === false && <Alert severity='warning'>{text.saveConversationFailed}</Alert>}
        </Stack>)}
        {uncertain && !busy && <ProviderInput input={uncertain.providerInput}
            label={format.fill(text.uncertainInput, { host: uncertain.provider.host })} />}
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
                {aliases.length > 0 && <Typography variant='caption'>{format.fill(text.aliasLegend, {
                    aliases: aliases.map(([ref, name]) => `${ref} = ${name}`).join(' · '),
                })}</Typography>}
                {preview.evidence.map(item => <Accordion key={item.id} disableGutters>
                    <AccordionSummary>{item.tool}</AccordionSummary>
                    <AccordionDetails><EvidenceDetails item={item} /></AccordionDetails>
                </Accordion>)}
                <ProviderInput input={preview.providerInput} label={text.previewInput} />
                <FormControlLabel label={text.saveConversation} control={<Checkbox disabled={busy} checked={saveConversation}
                    onChange={event => setSaveConversation(event.target.checked)} />} />
                <Stack direction='row' spacing={1}>
                    <Button variant='contained' disabled={busy} onClick={send}>{text.consent}</Button>
                    <Button disabled={busy} onClick={() => setPreview(undefined)}>{text.back}</Button>
                </Stack>
            </Stack>
        </Paper>}
        <EvidenceDrawer item={cited} onClose={() => setCited(undefined)} />
    </Stack>;
};
