// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { Alert, Box, Button, Stack, Typography } from '@mui/material';
import { SupportBundle, buildBundle, readHealth, saveBundle } from './diagnosticsApi';

const label = (key: string) => key.replace(/([A-Z])/g, ' $1').replace(/^./, first => first.toUpperCase());

const Value = ({ value }: { value: unknown }) => {
    if (value === null || value === undefined) return <>none</>;
    if (Array.isArray(value)) return value.length === 0 ? <>none</> : <Stack gap={0.5} sx={{ pl: 2 }}>{value.map((item, index) => <Box key={index}><Value value={item} /></Box>)}</Stack>;
    if (typeof value === 'object') {
        return <Stack gap={0.5} sx={{ pl: 2 }}>{Object.entries(value).map(([key, inner]) =>
            <Typography key={key} component='div'>{label(key)}: <Value value={inner} /></Typography>)}</Stack>;
    }
    return <>{String(value)}</>;
};

export const DiagnosticsPage = () => {
    const [health, setHealth] = useState<Record<string, unknown>>();
    const [failed, setFailed] = useState(false);
    const [bundle, setBundle] = useState<SupportBundle>();
    const [message, setMessage] = useState<string>();

    useEffect(() => {
        const controller = new AbortController();
        readHealth(controller.signal).then(setHealth, () => { if (!controller.signal.aborted) setFailed(true); });
        return () => controller.abort();
    }, []);

    const preview = () => {
        setMessage(undefined);
        buildBundle(new AbortController().signal).then(setBundle, (error: Error) => setMessage(error.message));
    };
    const save = () => bundle && saveBundle(bundle)
        .then(() => setMessage('Saved. The server recorded only the size and ruleset version when it created the preview.'), (error: Error) => setMessage(error.message));

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
            <Typography variant='h1' component='h1'>Diagnostics</Typography>
            {failed && <Alert severity='warning'>Diagnostics are unavailable.</Alert>}
            {!health && !failed && <Typography color='text.secondary'>Running health checks…</Typography>}
            {health && Object.entries(health).map(([key, value]) => (
                <Box component='section' key={key}>
                    <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{label(key)}</Typography>
                    <Value value={value} />
                </Box>
            ))}
            <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>Support bundle</Typography>
                <Typography color='text.secondary'>
                    Names, aliases, tokens, keys, URL query strings, user folders in paths, IDs and notes are redacted on the server.
                    The preview below is the exact file that is saved. Nothing is uploaded. Recent errors are not included because the app has no structured error log.
                </Typography>
                <Box><Button variant='outlined' onClick={preview}>Preview support bundle</Button></Box>
                {bundle && <>
                    <Box component='pre' aria-label='Support bundle preview' tabIndex={0} sx={{ maxHeight: 400, overflow: 'auto', p: 1, border: 1, borderColor: 'divider', fontSize: 12 }}>{bundle.text}</Box>
                    {!bundle.recorded && <Typography variant='body2'>This bundle was built but its creation could not be recorded in the event store.</Typography>}
                    <Box><Button variant='contained' onClick={save}>Download support bundle</Button></Box>
                </>}
                {message && <Alert severity='info'>{message}</Alert>}
            </Box>
        </Box>
    );
};
