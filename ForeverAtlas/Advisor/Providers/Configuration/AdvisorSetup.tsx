// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, ReactNode, useState } from 'react';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { AdvisorStatus, ProviderKind } from '../../advisorApi';

export type SetupInput = { kind: ProviderKind; origin: string; model: string; apiKey?: string };

const origins = {
    [ProviderKind.OpenAiCompatible]: 'https://api.openai.com',
    [ProviderKind.Anthropic]: 'https://api.anthropic.com',
    [ProviderKind.Ollama]: 'http://127.0.0.1:11434',
};

export const AdvisorSetup = ({ status, busy, onConfigure, onDisable, children }: {
    status: AdvisorStatus; busy: boolean; onConfigure: (input: SetupInput) => void; onDisable: () => void; children: ReactNode;
}) => {
    const [kind, setKind] = useState(status.provider?.kind ?? ProviderKind.Ollama);
    const [origin, setOrigin] = useState(status.provider ? `${status.provider.local ? 'http' : 'https'}://${status.provider.host}` : origins[kind]);
    const local = kind === ProviderKind.Ollama;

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
            <Typography variant='h2'>Provider setup</Typography>
            {status.provider
                ? <Alert severity='info'>Active: {status.provider.model} at {status.provider.host} ({status.provider.local ? 'loopback' : 'external'}).</Alert>
                : <Alert severity='info'>Advisor is off. Configure a provider only if you want to use it.</Alert>}
            <Stack component='form' spacing={2} onSubmit={submit}>
                <TextField select label='Provider' value={kind} onChange={event => {
                    const next = Number(event.target.value) as ProviderKind;
                    setKind(next);
                    setOrigin(origins[next]);
                }} disabled={busy}>
                    <MenuItem value={ProviderKind.Ollama}>Ollama (local)</MenuItem>
                    <MenuItem value={ProviderKind.OpenAiCompatible}>OpenAI-compatible (external)</MenuItem>
                    <MenuItem value={ProviderKind.Anthropic}>Anthropic (external)</MenuItem>
                </TextField>
                <TextField label='Endpoint origin' value={origin} onChange={event => setOrigin(event.target.value)} disabled={busy} required
                    helperText={local ? 'Use the direct loopback HTTP origin, without a path. Disable Ollama cloud features (OLLAMA_NO_CLOUD=1) and do not use a forwarding service.' : 'Use a public HTTPS origin without a path, credentials or query string.'} />
                <TextField label='Model' name='model' defaultValue={status.provider?.model} required disabled={busy} slotProps={{ htmlInput: { maxLength: 100 } }} />
                {!local && <TextField label='API key' name='apiKey' type='password' autoComplete='new-password' required disabled={busy}
                    helperText='Stored by this app on the server, not in browser storage. Re-enter the key to replace the provider settings.'
                    slotProps={{ htmlInput: { maxLength: 2048 } }} />}
                <Stack direction='row' spacing={1} flexWrap='wrap' useFlexGap>
                    <Button type='submit' variant='contained' disabled={busy}>{status.provider ? 'Replace provider' : 'Save provider'}</Button>
                    {status.provider && <Button onClick={onDisable} disabled={busy}>Turn advisor off</Button>}
                </Stack>
            </Stack>
            {children}
        </Stack>
    </Paper>;
};
