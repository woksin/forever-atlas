// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { Button, TextArea } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useEffect, useId, useMemo, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { addonWaypointLimit, macroChunks, type RoutePreview, type RouteRequest } from './waypointRoute';
import './GatherMateWaypoints.css';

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
    const commandsId = useId();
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
        <div className='gather-mate-waypoints__stack'>
            <p className='gather-mate-waypoints__body'>
                {fillTemplate(text.summary, { count: lines.length.toLocaleString(locale) })}
            </p>
            <div className='gather-mate-waypoints__commands'>
                <label htmlFor={commandsId}>{fillTemplate(text.commands, { index: index + 1, total: chunks.length })}</label>
                <TextArea id={commandsId} value={chunks[index]} rows={2} readOnly />
            </div>
            <div className='gather-mate-waypoints__row gather-mate-waypoints__row--wrap'>
                <Button variant='ghost' onClick={() => setIndex(index - 1)} disabled={index === 0}>{text.previousChunk}</Button>
                <Button variant='ghost' onClick={() => setIndex(index + 1)} disabled={index + 1 >= chunks.length}>{text.nextChunk}</Button>
                <ExportNotice audience={ExportAudience.Private} />
                <Button variant='outline' onClick={copyChunk}>{text.copyChunk}</Button>
                <Button variant='outline' onClick={() => downloadText(mapId, lines)}>{text.downloadAll}</Button>
                <Button variant='outline' disabled={!waypoints?.length} onClick={exportToAddon}>{text.sendToAddon}</Button>
            </div>
            {copyStatus && <span className='gather-mate-waypoints__caption' role='status'>{copyStatus}</span>}
            {waypoints ? <span className='gather-mate-waypoints__caption'>{text.addonExpires}</span>
                : <span className='gather-mate-waypoints__caption'>{fillTemplate(text.addonLimit, { limit: addonWaypointLimit })}</span>}
            {addonStatus && <span className='gather-mate-waypoints__caption' role='status'>{addonStatus}</span>}
        </div>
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

    if (result === 'failed') return <Message severity='error' text={text.failed} />;
    if (!result) return <p role='status' className='gather-mate-waypoints__body'>{text.ordering}</p>;
    return <CommandChunks mapId={mapId} workspaceId={workspaceId} preview={result} />;
};
