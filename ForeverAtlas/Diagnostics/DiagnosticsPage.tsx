// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { Alert, Box, Button, Stack, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { stackedFormSx } from '../Design/responsive';
import { diagnosticsText } from './diagnosticsText';
import { useMessageFormat } from '../Localization/useMessageFormat';
import { BundleRequestError, SupportBundle, buildBundle, readHealth, saveBundle } from './diagnosticsApi';
import { CrashReportsPanel } from './Crashes/Reports/CrashReportsPanel';

const label = (key: string) => key.replace(/([A-Z])/g, ' $1').replace(/^./, first => first.toUpperCase());

const Value = ({ value }: { value: unknown }) => {
    const text = useTranslation(diagnosticsText);
    if (value === null || value === undefined) return <>{text.none}</>;
    if (Array.isArray(value)) return value.length === 0 ? <>{text.none}</> : <Stack gap={0.5} sx={{ pl: 2 }}>{value.map((item, index) => <Box key={index}><Value value={item} /></Box>)}</Stack>;
    if (typeof value === 'object') {
        return <Stack gap={0.5} sx={{ pl: 2 }}>{Object.entries(value).map(([key, inner]) =>
            <Typography key={key} component='div'>{label(key)}: <Value value={inner} /></Typography>)}</Stack>;
    }
    return <>{String(value)}</>;
};

export const DiagnosticsPage = () => {
    const text = useTranslation(diagnosticsText);
    const format = useMessageFormat();
    const [health, setHealth] = useState<Record<string, unknown>>();
    const [failed, setFailed] = useState(false);
    const [bundle, setBundle] = useState<SupportBundle>();
    const [message, setMessage] = useState<string>();
    const [attachments, setAttachments] = useState<string[]>([]);
    const bundleRequest = useRef<AbortController | undefined>(undefined);

    useEffect(() => {
        const controller = new AbortController();
        readHealth(controller.signal).then(setHealth, () => { if (!controller.signal.aborted) setFailed(true); });
        return () => {
            controller.abort();
            bundleRequest.current?.abort();
        };
    }, []);

    const changeAttachments = (ids: string[]) => {
        bundleRequest.current?.abort();
        setBundle(undefined);
        setMessage(undefined);
        setAttachments(ids);
    };
    const preview = () => {
        setMessage(undefined);
        bundleRequest.current?.abort();
        const controller = new AbortController();
        bundleRequest.current = controller;
        buildBundle(controller.signal, attachments).then(
            value => { if (!controller.signal.aborted) setBundle(value); },
            (error: Error) => { if (!controller.signal.aborted) setMessage(error instanceof BundleRequestError ? format.fill(text.bundle.buildFailed, { status: error.status }) : error.message); });
    };
    const save = () => bundle && saveBundle(bundle)
        .then(() => setMessage(text.saved), (error: Error) => setMessage(error.message));

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            {failed && <Alert severity='warning'>{text.unavailable}</Alert>}
            {!health && !failed && <Typography role='status' color='text.secondary'>{text.running}</Typography>}
            {health && Object.entries(health).map(([key, value]) => (
                <Box component='section' key={key}>
                    <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{label(key)}</Typography>
                    <Value value={value} />
                </Box>
            ))}
            <CrashReportsPanel attachments={attachments} changeAttachments={changeAttachments} />
            <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.bundle.title}</Typography>
                <Typography color='text.secondary'>
                    {text.bundle.redaction}
                </Typography>
                <Box sx={stackedFormSx}><Button variant='outlined' onClick={preview}>{text.bundle.preview}</Button></Box>
                {bundle && <>
                    <Box component='pre' role='region' aria-label={text.bundle.previewAria} tabIndex={0} sx={{ maxHeight: 400, overflow: 'auto', p: 1, whiteSpace: 'pre-wrap', overflowWrap: 'anywhere', border: 1, borderColor: 'divider', fontSize: 12 }}>{bundle.text}</Box>
                    {!bundle.recorded && <Typography variant='body2'>{text.bundle.notRecorded}</Typography>}
                    <Box sx={stackedFormSx}><Button variant='contained' onClick={save}>{text.bundle.download}</Button></Box>
                </>}
                {message && <Alert severity='info' role='status'>{message}</Alert>}
            </Box>
        </Box>
    );
};
