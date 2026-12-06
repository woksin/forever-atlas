// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Accordion, AccordionDetails, AccordionSummary, Button, Stack, Typography } from '@mui/material';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Evidence, ProviderKind } from '../../advisorApi';
import { advisorText } from '../../advisorText';
import { EvidenceDetails, EvidenceDrawer } from '../Evidence/EvidenceDrawer';
import { AnswerCard } from '../GroundedChat/AnswerCard';
import { Conversation } from './conversationApi';
import { downloadConversation } from './downloadConversation';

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
    return <Stack spacing={1}>
        <Typography variant='h3' sx={{ overflowWrap: 'anywhere' }}>{conversation.title}</Typography>
        <Typography variant='body2' sx={{ overflowWrap: 'anywhere' }}>{text.provider}: {providerName} · {provider.model} · {provider.host}</Typography>
        <Typography variant='body2'>{text.consented}: {dateTime(conversation.consentedAt)} · {text.answered}: {dateTime(conversation.answeredAt)}</Typography>
        <AnswerCard question={conversation.question} result={conversation.result} onEvidence={setCited} />
        <Accordion disableGutters>
            <AccordionSummary>{text.observations}</AccordionSummary>
            <AccordionDetails><Stack spacing={2}>
                {conversation.observations.map(item => <EvidenceDetails key={item.id} item={item} />)}
            </Stack></AccordionDetails>
        </Accordion>
        <Typography variant='body2' color='text.secondary'>{text.exportWarning}</Typography>
        <ExportNotice audience={ExportAudience.Private} />
        <Button sx={{ alignSelf: 'start' }} onClick={() => downloadConversation(conversation, text, providerName)}>{text.exportMarkdown}</Button>
        <EvidenceDrawer item={cited} onClose={() => setCited(undefined)} />
    </Stack>;
};
