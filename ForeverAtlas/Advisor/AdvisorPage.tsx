// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Link } from 'react-router-dom';
import { Alert, Button, Stack, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ConversationHistory } from './Chat/Conversations/ConversationHistory';
import { AdvisorChat } from './Chat/GroundedChat/AdvisorChat';
import { McpDisclosure } from './Mcp/Loopback/McpDisclosure';
import { AssistantProposals } from './Mcp/Proposals/Inbox/AssistantProposals';
import { advisorApi, advisorFailure, AdvisorStatus } from './advisorApi';
import { advisorText } from './advisorText';

const WorkspaceAdvisor = ({ workspace }: { workspace: string }) => {
    const { page: text, conversations, failures } = useTranslation(advisorText);
    const [settings, setSettings] = useState<AdvisorStatus>();
    const [historyOpen, setHistoryOpen] = useState(false);
    const [historyRevision, setHistoryRevision] = useState(0);
    const [attempt, setAttempt] = useState(0);
    const [busy, setBusy] = useState(true);
    const [message, setMessage] = useState<string>();
    useEffect(() => {
        const controller = new AbortController();
        void advisorApi.status(workspace, controller.signal).then(setSettings, error => {
            if (!controller.signal.aborted) setMessage(advisorFailure(error, text.loadFailed, failures));
        }).finally(() => { if (!controller.signal.aborted) setBusy(false); });
        return () => controller.abort();
    }, [workspace, attempt]); // eslint-disable-line react-hooks/exhaustive-deps

    const reload = () => {
        setBusy(true);
        setMessage(undefined);
        setAttempt(value => value + 1);
    };
    return <Stack spacing={2}>
        {message && <Alert severity='error' action={<Button disabled={busy} onClick={reload}>{text.reload}</Button>}>{message}</Alert>}
        {settings ? settings.provider && !settings.consentRequired
            ? <AdvisorChat workspace={workspace} allowed={settings.allowed} provider={settings.provider} remainingToday={settings.remainingToday}
                onSaved={() => setHistoryRevision(previous => previous + 1)} />
            : <Alert severity='info'><Link to='/settings#ai-advisor'>{text.configureInSettings}</Link></Alert>
            : busy && <Typography>{text.loadingSettings}</Typography>}
        <Button sx={{ alignSelf: 'start' }} disabled={busy} aria-expanded={historyOpen} onClick={() => setHistoryOpen(value => !value)}>
            {historyOpen ? conversations.hide : conversations.title}
        </Button>
        {historyOpen && <ConversationHistory workspace={workspace} revision={historyRevision} />}
        <McpDisclosure workspace={workspace} />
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
