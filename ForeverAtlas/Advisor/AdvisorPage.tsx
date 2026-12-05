// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Link } from 'react-router-dom';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ConversationHistory } from './Chat/Conversations/ConversationHistory';
import { AdvisorChat } from './Chat/GroundedChat/AdvisorChat';
import { AssistantProposals } from './Mcp/Proposals/Inbox/AssistantProposals';
import { AdvisorSetup } from './Providers/Configuration/AdvisorSetup';
import { AdvisorPrivacy } from './Providers/Privacy/AdvisorPrivacy';
import { advisorApi, advisorFailure, AdvisorStatus } from './advisorApi';
import { advisorText } from './advisorText';

const WorkspaceAdvisor = ({ workspace }: { workspace: string }) => {
    const { page: text, conversations, failures } = useTranslation(advisorText);
    const [settings, setSettings] = useState<AdvisorStatus>();
    const [historyOpen, setHistoryOpen] = useState(false);
    const [historyRevision, setHistoryRevision] = useState(0);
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
    }, [workspace]); // eslint-disable-line react-hooks/exhaustive-deps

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

    return <Stack spacing={2}>
        {message && <Alert severity='error' action={<Button disabled={busy} onClick={() => void update()}>{text.reload}</Button>}>{message}</Alert>}
        {settings ? <>
            <AdvisorSetup key={version} status={settings} busy={busy}
                onConfigure={input => void update(signal => advisorApi.configure(workspace, input, signal))}
                onDisable={() => void update(signal => advisorApi.disable(workspace, signal))}>
                <AdvisorPrivacy allowed={settings.allowed} busy={busy} onSave={allowed => void update(signal => advisorApi.privacy(workspace, allowed, signal))} />
            </AdvisorSetup>
            {settings.provider && <AdvisorChat key={version} workspace={workspace} allowed={settings.allowed} setupBusy={busy}
                onSaved={() => setHistoryRevision(previous => previous + 1)} />}
        </> : busy && <Typography>{text.loadingSettings}</Typography>}
        <Button sx={{ alignSelf: 'start' }} disabled={busy} aria-expanded={historyOpen} onClick={() => setHistoryOpen(value => !value)}>
            {historyOpen ? conversations.hide : conversations.title}
        </Button>
        {historyOpen && <ConversationHistory workspace={workspace} revision={historyRevision} />}
        {(settings || !busy) && <AssistantProposals workspace={workspace} />}
    </Stack>;
};

export const AdvisorPage = () => {
    const { page: text } = useTranslation(advisorText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const workspace = selected?.id.toString();
    return <Stack spacing={2}>
        <Typography variant='h1'>{text.title}</Typography>
        <Typography color='text.secondary'>{text.intro}</Typography>
        <Button component={Link} to={workspace ? `/today?workspace=${workspace}` : '/today'} sx={{ alignSelf: 'start' }}>{text.openToday}</Button>
        {workspace ? <WorkspaceAdvisor key={workspace} workspace={workspace} /> :
            <Typography>{isLoading ? text.loadingWorkspaces : isFailed ? text.workspacesFailed : text.selectWorkspace}</Typography>}
    </Stack>;
};
