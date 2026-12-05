// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useEffect, useState } from 'react';
import { Alert, Button, Stack } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { workspacesText } from '../../workspacesText';

interface OverLimit { section: string; count: number; limit: number }

export interface WorkspaceExportDownloadProps {
    workspaceId: string;
    children: ReactNode;
}

/**
 * Downloads the workspace export. When a section holds more than an import accepts the file would not be a backup, so
 * the download is withheld and the page names the sections to trim; nothing is cut to fit (ADR 0136).
 */
export const WorkspaceExportDownload = ({ workspaceId, children }: WorkspaceExportDownloadProps) => {
    const { exporting: text, importing } = useTranslation(workspacesText);
    const format = useMessageFormat();
    const language = format.locale?.split('-')[0] === 'nb' ? 'nb' : 'en';
    const [over, setOver] = useState<OverLimit[]>();
    const [failed, setFailed] = useState(false);

    useEffect(() => {
        const abort = new AbortController();
        setOver(undefined);
        setFailed(false);
        fetch(`/api/workspaces/${workspaceId}/export/limits`, { signal: abort.signal })
            .then(response => response.ok ? response.json() as Promise<OverLimit[]> : Promise.reject(new Error(String(response.status))))
            .then(setOver)
            .catch(() => { if (!abort.signal.aborted) setFailed(true); });
        return () => abort.abort();
    }, [workspaceId]);

    const sectionNames = importing.sections as Record<string, string>;
    return (
        <Stack spacing={1} alignItems='flex-start'>
            {over?.map(row => (
                <Alert key={row.section} severity='warning'>
                    {format.fill(text.overLimit, { section: sectionNames[row.section] ?? row.section, count: row.count, limit: row.limit })}
                </Alert>
            ))}
            {failed && <Alert severity='warning'>{text.limitsUnavailable}</Alert>}
            <Button variant='outlined' component='a' href={`/api/workspaces/${workspaceId}/export?locale=${language}`} disabled={over === undefined || over.length > 0}>
                {children}
            </Button>
        </Stack>
    );
};
