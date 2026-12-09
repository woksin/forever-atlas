// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Evidence, ProviderKind } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { EvidenceDetails, EvidenceDrawer } from '../Evidence/EvidenceDrawer';
import { AnswerCard } from '../GroundedChat/AnswerCard';
import { Conversation } from './conversationApi';
import { downloadConversation } from './downloadConversation';
import '../../advisor.css';

export const ConversationDetail = ({ conversation }: { conversation: Conversation }) => {
    const { conversations: text, setup } = useTranslation(advisorText);
    const { dateTime } = useMessageFormat();
    const [cited, setCited] = useState<Evidence>();
    const providerNames = {
        [ProviderKind.OpenAiCompatible]: setup.openAi,
        [ProviderKind.Anthropic]: setup.anthropic,
        [ProviderKind.Ollama]: setup.ollama,
        [ProviderKind.LocalOpenAiCompatible]: setup.kinds.localOpenAi,
    };
    const { provider } = conversation;
    const providerName = providerNames[provider.kind];
    return <div className='advisor-stack'>
        <h3 className='advisor-subheading advisor-text--wrap'>{conversation.title}</h3>
        <p className='advisor-text advisor-text--small advisor-text--wrap'>{text.provider}: {providerName} · {provider.model} · {provider.host}</p>
        <p className='advisor-text advisor-text--small'>{text.consented}: {dateTime(conversation.consentedAt)} · {text.answered}: {dateTime(conversation.answeredAt)}</p>
        <AnswerCard question={conversation.question} result={conversation.result} onEvidence={setCited} />
        <details className='advisor-details'>
            <summary>{text.observations}</summary>
            <div className='advisor-stack advisor-stack--roomy'>
                {conversation.observations.map(item => <EvidenceDetails key={item.id} item={item} />)}
            </div>
        </details>
        <p className='advisor-text advisor-text--small advisor-text--secondary'>{text.exportWarning}</p>
        <ExportNotice audience={ExportAudience.Private} />
        <Button className='advisor-start' variant='ghost' onClick={() => downloadConversation(conversation, text, providerName)}>{text.exportMarkdown}</Button>
        <EvidenceDrawer item={cited} onClose={() => setCited(undefined)} />
    </div>;
};
