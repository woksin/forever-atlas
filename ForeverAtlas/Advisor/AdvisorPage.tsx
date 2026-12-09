// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { AtlasLink, AtlasLinkButton } from '../Design/AtlasLink';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ConversationHistory } from './Chat/Conversations/ConversationHistory';
import { AdvisorChat } from './Chat/GroundedChat/AdvisorChat';
import { McpDisclosure } from './Mcp/Loopback/McpDisclosure';
import { AssistantProposals } from './Mcp/Proposals/Inbox/AssistantProposals';
import { advisorApi, advisorFailure, AdvisorStatus } from './advisorApi';
import { advisorText } from './advisorText';
import './advisor.css';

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
    }, [workspace, attempt]);

    const reload = () => {
        setBusy(true);
        setMessage(undefined);
        setAttempt(value => value + 1);
    };
    return <div className='advisor-stack advisor-stack--roomy'>
        {message && <div role='alert' className='advisor-alert'>
            <Message severity='error' text={message} live={false} />
            <Button variant='ghost' disabled={busy} onClick={reload}>{text.reload}</Button>
        </div>}
        {settings ? settings.provider && !settings.consentRequired
            ? <AdvisorChat workspace={workspace} allowed={settings.allowed} provider={settings.provider} remainingToday={settings.remainingToday}
                onSaved={() => setHistoryRevision(previous => previous + 1)} />
            : <div role='alert'><Message severity='info' live={false}><AtlasLink to='/settings#ai-advisor'>{text.configureInSettings}</AtlasLink></Message></div>
            : busy && <p className='advisor-text'>{text.loadingSettings}</p>}
        <Button className='advisor-start' variant='ghost' disabled={busy} aria-expanded={historyOpen} onClick={() => setHistoryOpen(value => !value)}>
            {historyOpen ? conversations.hide : conversations.title}
        </Button>
        {historyOpen && <ConversationHistory workspace={workspace} revision={historyRevision} />}
        <McpDisclosure workspace={workspace} />
        {(settings || !busy) && <AssistantProposals workspace={workspace} />}
    </div>;
};

export const AdvisorPage = () => {
    const { page: text } = useTranslation(advisorText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const workspace = selected?.id.toString();
    return <div className='advisor-stack advisor-stack--roomy'>
        <h1 className='advisor-title'>{text.title}</h1>
        <p className='advisor-text advisor-text--secondary'>{text.intro}</p>
        <AtlasLinkButton variant='ghost' to={workspace ? `/today?workspace=${workspace}` : '/today'} className='advisor-start'>{text.openToday}</AtlasLinkButton>
        {workspace ? <WorkspaceAdvisor key={workspace} workspace={workspace} /> :
            <p className='advisor-text'>{isLoading ? text.loadingWorkspaces : isFailed ? text.workspacesFailed : text.selectWorkspace}</p>}
    </div>;
};
