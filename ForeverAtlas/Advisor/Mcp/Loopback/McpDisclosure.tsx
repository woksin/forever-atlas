// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { request } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import '../../advisor.css';

type Release = { at: string; clientGrantId: string; operation: string; result: string };

export const McpDisclosure = ({ workspace }: { workspace: string }) => {
    const { mcpDisclosure: text } = useTranslation(advisorText);
    const format = useMessageFormat();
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
        <div className='advisor-stack'>
            <p className='advisor-text advisor-text--small'>{text.notice}</p>
            <Button className='advisor-start' variant='ghost' disabled={busy} onClick={() => void refresh()}>{text.load}</Button>
            {failed && <Message severity='error' text={text.failed} />}
            {releases?.length === 0 && <p className='advisor-text'>{text.empty}</p>}
            {releases?.map((release, index) => <details key={`${release.at}:${release.clientGrantId}:${index}`}>
                <summary>{release.operation} · {format.dateTime(release.at)} · {release.clientGrantId}</summary>
                <pre className='advisor-pre'>{release.result}</pre>
            </details>)}
        </div>
    </details>;
};
