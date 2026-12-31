// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { ReactNode, useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspacesText } from '../../workspacesText';
import { rememberWorkspaceExport } from './exportReceipt';
import { ForWorkspace } from './Limits/ExportLimits';
import './WorkspaceExportDownload.css';

const maxRechecks = 5;
const recheckDelay = 2_000;

export interface WorkspaceExportDownloadProps {
    workspaceId: string;
    children: ReactNode;
}

/**
 * Downloads the workspace export. When a section holds more than an import accepts the file would not be a backup, so
 * the download is withheld and the page names the sections to trim; nothing is cut to fit (ADR 0136).
 */
export const WorkspaceExportDownload = ({ workspaceId, children }: WorkspaceExportDownloadProps) => {
    const { exporting: text, importing, selector } = useTranslation(workspacesText);
    const format = useMessageFormat();
    const language = format.locale?.split('-')[0] === 'nb' ? 'nb' : 'en';
    const limitsRequest = { workspaceId: Guid.parse(workspaceId) };
    const [limits, checkLimits] = ForWorkspace.use(limitsRequest);
    const settled = limits.isReady && !limits.isPerforming;
    const over = settled && limits.isSuccess ? limits.data?.sections : undefined;
    // A workspace created a moment ago is not listed yet, and the check then answers without any limits.
    const [rechecks, setRechecks] = useState({ workspaceId, count: 0 });
    const rechecked = rechecks.workspaceId === workspaceId ? rechecks.count : 0;
    const notListedYet = settled && limits.isSuccess && !over && rechecked < maxRechecks;
    const failed = settled && !over && !notListedYet;
    const [downloading, setDownloading] = useState(false);
    const [downloadError, setDownloadError] = useState<string>();

    useEffect(() => {
        setDownloadError(undefined);
    }, [workspaceId]);

    useEffect(() => {
        if (!notListedYet) return;
        const timer = setTimeout(() => {
            setRechecks({ workspaceId, count: rechecked + 1 });
            void checkLimits({ workspaceId: Guid.parse(workspaceId) });
        }, recheckDelay);
        return () => clearTimeout(timer);
    }, [notListedYet, workspaceId, rechecked, checkLimits]);

    const checkAgain = () => { void checkLimits(limitsRequest); };

    const download = async () => {
        setDownloading(true);
        setDownloadError(undefined);
        try {
            const response = await fetch(`/api/workspaces/${workspaceId}/export?locale=${language}`);
            const contentType = response.headers.get('content-type');
            if (!response.ok || !contentType?.startsWith('application/json') || !response.headers.has('content-disposition')) {
                const refusal = contentType?.startsWith('text/plain') ? await response.text() : undefined;
                setDownloadError(refusal || text.downloadUnavailable);
                return;
            }
            const url = URL.createObjectURL(await response.blob());
            const link = document.createElement('a');
            link.href = url;
            link.download = 'forever-atlas-workspace.json';
            link.click();
            setTimeout(() => URL.revokeObjectURL(url), 1000);
            rememberWorkspaceExport(workspaceId);
        } catch {
            setDownloadError(text.downloadUnavailable);
        } finally {
            setDownloading(false);
        }
    };

    const sectionNames = importing.sections as Record<string, string>;
    return (
        <div className='workspace-export'>
            <ExportNotice audience={ExportAudience.Private} />
            {over?.map(row => (
                <div key={row.section} role='alert'><Message severity='warn' live={false}
                    text={format.fill(text.overLimit, { section: sectionNames[row.section] ?? row.section, count: row.count, limit: row.limit })} /></div>
            ))}
            {failed && (
                <div role='alert'>
                    <Message severity='warn' text={text.limitsUnavailable} live={false} />
                    <Button variant='outline' onClick={checkAgain}>{selector.retry}</Button>
                </div>
            )}
            {downloadError && <div role='alert'><Message severity='warn' text={downloadError} live={false} /></div>}
            <Button variant='outline' onClick={download} disabled={downloading || over === undefined || over.length > 0}>
                {children}
            </Button>
        </div>
    );
};
