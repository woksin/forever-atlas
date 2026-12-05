// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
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
    const [copyStatus, setCopyStatus] = useState('');
    const [addonStatus, setAddonStatus] = useState('');
    const exportToAddon = () => {
        if (!waypoints?.length) return;
        const generatedAt = Math.floor(Date.now() / 1000);
        const document = { schema: 1, generatedAt, expiresAt: generatedAt + 86_400, scope: { workspaceId }, waypoints };
        const file = new Blob([JSON.stringify(document)], { type: 'application/json' });
        if (file.size > 256 * 1024) {
            setAddonStatus('The route is too large for the addon cache. Download the text route instead.');
            return;
        }
        download(file, 'forever-atlas-route.json');
        setAddonStatus('Use Connector write-route --from forever-atlas-route.json, then reload and open Route in Forever Atlas.');
    };
    const copyChunk = async () => {
        try {
            await navigator.clipboard.writeText(chunks[index]);
            setCopyStatus(`Copied chunk ${index + 1}.`);
        } catch {
            setCopyStatus('Clipboard unavailable. Select the text to copy it manually or download the route.');
        }
    };

    return (
        <Stack spacing={1}>
            <Typography variant='body2'>
                {lines.length.toLocaleString()} waypoints in route order. Paste a chunk into a macro or TomTom’s /ttpaste window.
                In chat, submit one line at a time. The text file contains the whole route.
            </Typography>
            <TextField label={`Commands · chunk ${index + 1} of ${chunks.length}`} value={chunks[index]} multiline minRows={2}
                slotProps={{ input: { readOnly: true } }} sx={{ '& textarea': { fontFamily: 'monospace' } }} />
            <Stack direction='row' flexWrap='wrap' gap={1}>
                <Button onClick={() => setIndex(index - 1)} disabled={index === 0}>Previous chunk</Button>
                <Button onClick={() => setIndex(index + 1)} disabled={index + 1 >= chunks.length}>Next chunk</Button>
                <Button variant='outlined' onClick={copyChunk}>Copy chunk</Button>
                <Button variant='outlined' onClick={() => downloadText(mapId, lines)}>Download all waypoints</Button>
                <Button variant='outlined' disabled={!waypoints?.length} onClick={exportToAddon}>Send to addon</Button>
            </Stack>
            {copyStatus && <Typography variant='caption' role='status'>{copyStatus}</Typography>}
            {waypoints ? <Typography variant='caption'>Send to addon downloads a JSON file that expires in 24 hours.</Typography>
                : <Typography variant='caption'>The addon export supports up to {addonWaypointLimit} waypoints. The text export is still available.</Typography>}
            {addonStatus && <Typography variant='caption' role='status'>{addonStatus}</Typography>}
        </Stack>
    );
};

export const WaypointCommands = ({ workspaceId, mapId, points, startIndex }: RouteRequest & { workspaceId: string }) => {
    const [result, setResult] = useState<RoutePreview | 'failed'>();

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

    if (result === 'failed') return <Alert severity='error'>Could not generate the route. Close the preview to try again.</Alert>;
    if (!result) return <Typography role='status'>Ordering waypoints…</Typography>;
    return <CommandChunks mapId={mapId} workspaceId={workspaceId} preview={result} />;
};
