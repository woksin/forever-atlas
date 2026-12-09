// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { advisorApi, advisorFailure, AdvisorStatus } from '../advisorApi';
import { advisorText } from '../advisorText';
import { AdvisorSetup } from './Configuration/AdvisorSetup';
import { ExternalConsent } from './Consent/ExternalConsent';
import { AdvisorPrivacy } from './Privacy/AdvisorPrivacy';
import '../advisor.css';

export const AdvisorSettings = ({ workspace }: { workspace: string }) => {
    const { page: text, failures } = useTranslation(advisorText);
    const [settings, setSettings] = useState<AdvisorStatus>();
    const [version, setVersion] = useState(0);
    const [busy, setBusy] = useState(true);
    const [message, setMessage] = useState<string>();
    const lifetime = useRef<AbortController | null>(null);
    useEffect(() => {
        const controller = new AbortController();
        lifetime.current = controller;
        void advisorApi.status(workspace, controller.signal).then(setSettings, error => {
            if (!controller.signal.aborted) setMessage(advisorFailure(error, text.loadFailed, failures));
        }).finally(() => { if (!controller.signal.aborted) setBusy(false); });
        return () => controller.abort();
    }, [workspace]);

    const update = async (save?: (signal: AbortSignal) => Promise<void>) => {
        if (!lifetime.current || busy) return;
        const { signal } = lifetime.current;
        setBusy(true);
        setMessage(undefined);
        try {
            if (save) await save(signal);
            setSettings(await advisorApi.status(workspace, signal));
            setVersion(previous => previous + 1);
        } catch (error) {
            if (!signal.aborted) setMessage(advisorFailure(error, text.updateFailed, failures));
        } finally { if (!signal.aborted) setBusy(false); }
    };

    return <div className='advisor-stack advisor-stack--roomy'>
        {message && <div role='alert' className='advisor-alert'>
            <Message severity='error' text={message} live={false} />
            <Button variant='ghost' disabled={busy} onClick={() => void update()}>{text.reload}</Button>
        </div>}
        {settings ? <AdvisorSetup key={version} status={settings} busy={busy}
            onConfigure={input => void update(signal => advisorApi.configure(workspace, input, signal))}
            onDisable={() => void update(signal => advisorApi.disable(workspace, signal))}>
            <ExternalConsent key={settings.configurationRevision ?? undefined} status={settings} busy={busy}
                onAllow={target => void update(signal => advisorApi.consent(workspace, target, signal))}
                onRevoke={() => void update(signal => advisorApi.revoke(workspace, signal))} />
            <AdvisorPrivacy allowed={settings.allowed} busy={busy} onSave={allowed => void update(signal => advisorApi.privacy(workspace, allowed, signal))} />
        </AdvisorSetup> : busy && <p className='advisor-text'>{text.loadingSettings}</p>}
    </div>;
};
