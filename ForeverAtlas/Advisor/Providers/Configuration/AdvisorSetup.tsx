// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, ReactNode, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { AdvisorStatus, ProviderKind } from '../../advisorApi';
import { advisorText } from '../../advisorText';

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

    return <Paper variant='outlined' sx={{ p: 2 }}>
        <Stack spacing={2}>
            <Typography variant='h2'>{text.title}</Typography>
            {status.provider
                ? <Alert severity='info'>{text.active.replace('{model}', status.provider.model).replace('{host}', status.provider.host).replace('{scope}', status.provider.local ? text.loopback : text.external)}</Alert>
                : <Alert severity='info'>{text.off}</Alert>}
            <Stack component='form' spacing={2} onSubmit={submit}>
                <TextField select label={text.provider} value={kind} onChange={event => {
                    const next = Number(event.target.value) as ProviderKind;
                    setKind(next);
                    setOrigin(origins[next]);
                }} disabled={busy}>
                    <MenuItem value={ProviderKind.Ollama}>{text.ollama}</MenuItem>
                    <MenuItem value={ProviderKind.LocalOpenAiCompatible}>{text.kinds.localOpenAi}</MenuItem>
                    <MenuItem value={ProviderKind.OpenAiCompatible}>{text.openAi}</MenuItem>
                    <MenuItem value={ProviderKind.Anthropic}>{text.anthropic}</MenuItem>
                </TextField>
                <TextField label={text.origin} value={origin} onChange={event => setOrigin(event.target.value)} disabled={busy} required
                    helperText={local ? text.originLocalHelp : text.originExternalHelp} />
                <TextField label={text.model} name='model' defaultValue={status.provider?.model} required disabled={busy} slotProps={{ htmlInput: { maxLength: 100 } }} />
                {!local && <TextField label={text.apiKey} name='apiKey' type='password' autoComplete='new-password' required disabled={busy}
                    helperText={text.apiKeyHelp}
                    slotProps={{ htmlInput: { maxLength: 2048 } }} />}
                <Stack direction='row' spacing={1} flexWrap='wrap' useFlexGap>
                    <Button type='submit' variant='contained' disabled={busy}>{status.provider ? text.replace : text.saveProvider}</Button>
                    {status.provider && <Button onClick={onDisable} disabled={busy}>{text.turnOff}</Button>}
                </Stack>
            </Stack>
            {children}
        </Stack>
    </Paper>;
};
