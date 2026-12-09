// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, ReactNode, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Dropdown } from '@cratis/components/Dropdown';
import { AdvisorStatus, ProviderKind } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import '../../advisor.css';

export type SetupInput = { kind: ProviderKind; origin: string; model: string; apiKey?: string };

const origins = {
    [ProviderKind.OpenAiCompatible]: 'https://api.openai.com',
    [ProviderKind.Anthropic]: 'https://api.anthropic.com',
    [ProviderKind.Ollama]: 'http://127.0.0.1:11434',
    [ProviderKind.LocalOpenAiCompatible]: 'http://127.0.0.1:1234',
};

export const AdvisorSetup = ({ status, busy, onConfigure, onDisable, children }: {
    status: AdvisorStatus; busy: boolean; onConfigure: (input: SetupInput) => void; onDisable: () => void; children: ReactNode;
}) => {
    const { setup: text } = useTranslation(advisorText);
    const id = useId();
    const [kind, setKind] = useState(status.provider?.kind ?? ProviderKind.Ollama);
    const [origin, setOrigin] = useState(status.provider ? `${status.provider.local ? 'http' : 'https'}://${status.provider.host}` : origins[kind]);
    const local = kind === ProviderKind.Ollama || kind === ProviderKind.LocalOpenAiCompatible;

    const submit = (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        const form = new FormData(event.currentTarget);
        const apiKey = local ? undefined : String(form.get('apiKey') ?? '');
        const input = event.currentTarget.elements.namedItem('apiKey');
        if (input instanceof HTMLInputElement) input.value = '';
        onConfigure({ kind, origin, model: String(form.get('model') ?? '').trim(), apiKey });
    };

    const kinds = [
        { value: ProviderKind.Ollama, label: text.ollama },
        { value: ProviderKind.LocalOpenAiCompatible, label: text.kinds.localOpenAi },
        { value: ProviderKind.OpenAiCompatible, label: text.openAi },
        { value: ProviderKind.Anthropic, label: text.anthropic },
    ];

    return <Surface as='section' className='advisor-card'>
        <h2 className='advisor-heading'>{text.title}</h2>
        <div role='alert'><Message severity='info' live={false}
            text={status.provider
                ? text.active.replace('{model}', status.provider.model).replace('{host}', status.provider.host).replace('{scope}', status.provider.local ? text.loopback : text.external)
                : text.off} /></div>
        <form className='advisor-stack advisor-stack--roomy' onSubmit={submit}>
            <div className='advisor-field'>
                <label id={`${id}-provider-label`} htmlFor={`${id}-provider`}>{text.provider}</label>
                <Dropdown<ProviderKind | null> id={`${id}-provider`} aria-labelledby={`${id}-provider-label`} placeholder='' options={kinds}
                    optionLabel='label' optionValue='value' value={kind} disabled={busy} onChange={value => {
                        if (value === null || value === undefined) return;
                        const next = Number(value) as ProviderKind;
                        setKind(next);
                        setOrigin(origins[next]);
                    }} />
            </div>
            <div className='advisor-field'>
                <label htmlFor={`${id}-origin`}>{text.origin}</label>
                <TextInput id={`${id}-origin`} aria-describedby={`${id}-origin-help`} value={origin} onChange={setOrigin} disabled={busy} required />
                <p id={`${id}-origin-help`} className='advisor-text advisor-text--secondary advisor-text--caption'>{local ? text.originLocalHelp : text.originExternalHelp}</p>
            </div>
            <div className='advisor-field'>
                <label htmlFor={`${id}-model`}>{text.model}</label>
                <TextInput id={`${id}-model`} name='model' defaultValue={status.provider?.model} required disabled={busy} maxLength={100} />
            </div>
            {!local && <div className='advisor-field'>
                <label htmlFor={`${id}-key`}>{text.apiKey}</label>
                <TextInput id={`${id}-key`} name='apiKey' type='password' autoComplete='new-password' aria-describedby={`${id}-key-help`} required disabled={busy} maxLength={2048} />
                <p id={`${id}-key-help`} className='advisor-text advisor-text--secondary advisor-text--caption'>{text.apiKeyHelp}</p>
            </div>}
            <div className='advisor-row'>
                <Button type='submit' disabled={busy}>{status.provider ? text.replace : text.saveProvider}</Button>
                {status.provider && <Button variant='ghost' onClick={onDisable} disabled={busy}>{text.turnOff}</Button>}
            </div>
        </form>
        {children}
    </Surface>;
};
