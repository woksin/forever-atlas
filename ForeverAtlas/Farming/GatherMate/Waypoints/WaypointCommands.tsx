// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { addonWaypointLimit, macroChunks, type RoutePreview, type RouteRequest } from './waypointRoute';

const download = (file: Blob, filename: string) => {
    const url = URL.createObjectURL(file);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    try {
        document.body.append(link);
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};

const downloadText = (mapId: number, lines: readonly string[]) =>
    download(new Blob([lines.join('\n'), '\n'], { type: 'text/plain;charset=utf-8' }), `forever-atlas-map-${mapId}-waypoints.txt`);

const CommandChunks = ({ mapId, workspaceId, preview: { lines, waypoints } }: { mapId: number; workspaceId: string; preview: RoutePreview }) => {
    const chunks = useMemo(() => macroChunks(lines), [lines]);
    const [index, setIndex] = useState(0);
    const { waypoints: text } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;
    const [copyStatus, setCopyStatus] = useState('');
    const [addonStatus, setAddonStatus] = useState('');
    const exportToAddon = () => {
        if (!waypoints?.length) return;
        const generatedAt = Math.floor(Date.now() / 1000);
        const document = { schema: 1, generatedAt, expiresAt: generatedAt + 86_400, scope: { workspaceId }, waypoints };
        const file = new Blob([JSON.stringify(document)], { type: 'application/json' });
        if (file.size > 256 * 1024) {
            setAddonStatus(text.tooLarge);
            return;
        }
        download(file, 'forever-atlas-route.json');
        setAddonStatus(text.addonSent);
    };
    const copyChunk = async () => {
        try {
            await navigator.clipboard.writeText(chunks[index]);
            setCopyStatus(fillTemplate(text.copied, { index: index + 1 }));
        } catch {
            setCopyStatus(text.clipboardUnavailable);
        }
    };

    return (
        <Stack spacing={1}>
            <Typography variant='body2'>
                {fillTemplate(text.summary, { count: lines.length.toLocaleString(locale) })}
            </Typography>
            <TextField label={fillTemplate(text.commands, { index: index + 1, total: chunks.length })} value={chunks[index]} multiline minRows={2}
                slotProps={{ input: { readOnly: true } }} sx={{ '& textarea': { fontFamily: 'monospace' } }} />
            <Stack direction='row' flexWrap='wrap' gap={1}>
                <Button onClick={() => setIndex(index - 1)} disabled={index === 0}>{text.previousChunk}</Button>
                <Button onClick={() => setIndex(index + 1)} disabled={index + 1 >= chunks.length}>{text.nextChunk}</Button>
                <ExportNotice audience={ExportAudience.Private} />
                <Button variant='outlined' onClick={copyChunk}>{text.copyChunk}</Button>
                <Button variant='outlined' onClick={() => downloadText(mapId, lines)}>{text.downloadAll}</Button>
                <Button variant='outlined' disabled={!waypoints?.length} onClick={exportToAddon}>{text.sendToAddon}</Button>
            </Stack>
            {copyStatus && <Typography variant='caption' role='status'>{copyStatus}</Typography>}
            {waypoints ? <Typography variant='caption'>{text.addonExpires}</Typography>
                : <Typography variant='caption'>{fillTemplate(text.addonLimit, { limit: addonWaypointLimit })}</Typography>}
            {addonStatus && <Typography variant='caption' role='status'>{addonStatus}</Typography>}
        </Stack>
    );
};

export const WaypointCommands = ({ workspaceId, mapId, points, startIndex }: RouteRequest & { workspaceId: string }) => {
    const [result, setResult] = useState<RoutePreview | 'failed'>();
    const { waypoints: text } = useTranslation(farmingText);

    useEffect(() => {
        try {
            const worker = new Worker(new URL('./waypointRoute.worker.ts', import.meta.url), { type: 'module' });
            worker.onmessage = (event: MessageEvent<RoutePreview>) => setResult(event.data);
            worker.onerror = () => setResult('failed');
            worker.onmessageerror = () => setResult('failed');
            worker.postMessage({ mapId, points, startIndex } satisfies RouteRequest);
            return () => worker.terminate();
        } catch {
            setResult('failed');
        }
    }, [mapId, points, startIndex]);

    if (result === 'failed') return <Alert severity='error'>{text.failed}</Alert>;
    if (!result) return <Typography role='status'>{text.ordering}</Typography>;
    return <CommandChunks mapId={mapId} workspaceId={workspaceId} preview={result} />;
};
