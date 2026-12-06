// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { request } from '../../advisorApi';
import { advisorText } from '../../advisorText';

type Release = { at: string; clientGrantId: string; operation: string; result: string };

export const McpDisclosure = ({ workspace }: { workspace: string }) => {
    const { mcpDisclosure: text } = useTranslation(advisorText);
    const [releases, setReleases] = useState<Release[]>();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);
    const active = useRef<AbortController | null>(null);
    useEffect(() => () => active.current?.abort(), []);

    const refresh = async () => {
        const controller = new AbortController();
        active.current = controller;
        setBusy(true);
        setFailed(false);
        setReleases(undefined);
        try { setReleases(await request<Release[]>(workspace, '/mcp-disclosure', controller.signal)); }
        catch { if (!controller.signal.aborted) setFailed(true); }
        finally { if (!controller.signal.aborted) setBusy(false); }
    };

    return <details>
        <summary>{text.title}</summary>
        <Stack spacing={1}>
            <Typography variant='body2'>{text.notice}</Typography>
            <Button sx={{ alignSelf: 'start' }} disabled={busy} onClick={() => void refresh()}>{text.load}</Button>
            {failed && <Alert severity='error'>{text.failed}</Alert>}
            {releases?.length === 0 && <Typography>{text.empty}</Typography>}
            {releases?.map((release, index) => <details key={`${release.at}:${release.clientGrantId}:${index}`}>
                <summary>{release.operation} · {new Date(release.at).toLocaleString()} · {release.clientGrantId}</summary>
                <Typography component='pre' sx={{ whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{release.result}</Typography>
            </details>)}
        </Stack>
    </details>;
};
