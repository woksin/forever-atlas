// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox, Surface, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { advisorApi, advisorFailure, Answer, Evidence, Preview, Provider } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { providerPolicy } from '../../Providers/providerPolicy';
import { DataClassOptions } from '../../Providers/Privacy/AdvisorPrivacy';
import { EvidenceDetails, EvidenceDrawer } from '../Evidence/EvidenceDrawer';
import { AnswerCard } from './AnswerCard';
import '../../advisor.css';

type SendDisclosure = Pick<Preview, 'id' | 'question' | 'provider' | 'providerInput'>;
type Turn = { disclosure: SendDisclosure; result: Answer };
type Phase = 'ready' | 'previewing' | 'asking';

const ProviderNotice = ({ provider }: { provider: Provider }) => {
    const { chat: text } = useTranslation(advisorText);
    const format = useMessageFormat();
    if (provider.local) return <div role='alert'><Message severity='info' text={format.fill(text.localNotice, { host: provider.host })} live={false} /></div>;
    const policy = providerPolicy(provider);
    return <div role='alert'><Message severity='warn' live={false}>{format.fill(text.externalNotice, { host: provider.host })}{' '}
        {policy ? <a href={policy} target='_blank' rel='noreferrer'>{text.privacyPolicy}</a> : text.checkPolicy}
    </Message></div>;
};

const ProviderInput = ({ input, label }: { input: string; label: string }) => <details>
    <summary>{label}</summary>
    <pre className='advisor-pre'>{input}</pre>
</details>;

export const AdvisorChat = ({ workspace, allowed, provider, remainingToday, onSaved }: {
    workspace: string; allowed: number; provider: Provider; remainingToday: number; onSaved: () => void;
}) => {
    const { chat: text, failures } = useTranslation(advisorText);
    const format = useMessageFormat();
    const questionId = useId();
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
    return <div className='advisor-stack advisor-stack--roomy'>
        <h2 className='advisor-heading'>{text.title}</h2>
        <p className='advisor-text advisor-text--secondary'>{text.intro}</p>
        <p className='advisor-text advisor-text--secondary advisor-text--caption'>{format.fill(text.remaining, { count: remaining })}</p>
        {!provider.local && <div role='alert'><Message severity='info' text={format.fill(text.externalNotice, { host: provider.host })} live={false} /></div>}
        {!allowed && <div role='alert'><Message severity='info' text={text.needClass} live={false} /></div>}
        {(turns.length > 0 || uncertain) && <Button className='advisor-start' variant='ghost' onClick={() => { setTurns([]); setUncertain(undefined); setCited(undefined); }}>{text.clear}</Button>}
        {turns.map(turn => <div className='advisor-stack' key={turn.disclosure.id}>
            <AnswerCard question={turn.disclosure.question} result={turn.result} onEvidence={setCited} />
            <ProviderInput input={turn.disclosure.providerInput} label={format.fill(text.sentInput, { host: turn.disclosure.provider.host })} />
            {turn.result.conversationSaved === true && <div role='alert'><Message severity='success' text={text.savedConversation} live={false} /></div>}
            {turn.result.conversationSaved === false && <div role='alert'><Message severity='warn' text={text.saveConversationFailed} live={false} /></div>}
        </div>)}
        {uncertain && !busy && <ProviderInput input={uncertain.providerInput}
            label={format.fill(text.uncertainInput, { host: uncertain.provider.host })} />}
        <form className='advisor-stack' onSubmit={prepare}>
            <div className='advisor-field'>
                <label htmlFor={questionId}>{text.question}</label>
                <TextArea id={questionId} value={question} onChange={setQuestion} disabled={!editing || !allowed} rows={3} maxLength={2000} />
            </div>
            <DataClassOptions offered={allowed} selected={mask} disabled={!editing} onSelect={setMask} />
            <Button type='submit' variant='outline' className='advisor-start' disabled={!editing || !question.trim() || !mask}>{text.preview}</Button>
        </form>
        {phase !== 'ready' && <div role='alert' className='advisor-alert'>
            <Message severity='info' text={phase === 'asking' ? text.waiting : text.reading} live={false} />
            <Button variant='ghost' onClick={() => run.current?.abort()}>{text.cancel}</Button>
        </div>}
        {message && <Message severity='error' text={message} />}
        {preview && <Surface as='section' className='advisor-card'>
            <h3 className='advisor-subheading'>{text.review}</h3>
            <ProviderNotice provider={preview.provider} />
            <p className='advisor-text advisor-text--wrap'>{preview.question}</p>
            <p className='advisor-text advisor-text--secondary'>{format.fill(text.previewNote, { time: format.time(preview.expiresAt) })}</p>
            {aliases.length > 0 && <p className='advisor-text advisor-text--caption'>{format.fill(text.aliasLegend, {
                aliases: aliases.map(([ref, name]) => `${ref} = ${name}`).join(' · '),
            })}</p>}
            {preview.evidence.map(item => <details key={item.id} className='advisor-details'>
                <summary>{item.tool}</summary>
                <EvidenceDetails item={item} />
            </details>)}
            <ProviderInput input={preview.providerInput} label={text.previewInput} />
            <Checkbox label={text.saveConversation} disabled={busy} checked={saveConversation} onChange={setSaveConversation} />
            <div className='advisor-row'>
                <Button disabled={busy} onClick={send}>{text.consent}</Button>
                <Button variant='ghost' disabled={busy} onClick={() => setPreview(undefined)}>{text.back}</Button>
            </div>
        </Surface>}
        <EvidenceDrawer item={cited} onClose={() => setCited(undefined)} />
    </div>;
};
