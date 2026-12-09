// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { advisorText } from '../../advisorText';
import { Conversation } from './conversationApi';

type AdvisorText = ReturnType<typeof advisorText.forLocale>;
export type ConversationLabels = AdvisorText['conversations'];

// Fence untrusted text as data, even if it contains markup or its own fences.
const literal = (value: string, language = ''): string => {
    const length = Math.max(2, ...Array.from(value.matchAll(/`+/g), match => match[0].length));
    const fence = '`'.repeat(length + 1);
    return `${fence}${language}\n${value}\n${fence}`;
};

export const downloadConversation = (conversation: Conversation, labels: ConversationLabels, provider: string): void => {
    const { result } = conversation;
    const markdown = [
        `# ${labels.title}`,
        literal(conversation.title),
        labels.exportWarning,
        `## ${labels.metadata}`,
        literal([
            `${labels.provider}: ${provider} · ${conversation.provider.model} · ${conversation.provider.host}`,
            `${labels.consented}: ${conversation.consentedAt}`,
            `${labels.answered}: ${conversation.answeredAt}`,
            `${labels.updated}: ${conversation.updatedAt}`,
        ].join('\n')),
        `## ${labels.question}`,
        literal(conversation.question),
        `## ${labels.interpretation}`,
        ...(result.unsupported ? [labels.unsupported] : []),
        literal(result.answer),
        ...(result.assumptions.length ? [`## ${labels.assumptions}`, literal(result.assumptions.join('\n'))] : []),
        ...(result.uncertainties.length ? [`## ${labels.uncertainties}`, literal(result.uncertainties.join('\n'))] : []),
        `## ${labels.citations}`,
        literal(JSON.stringify(result.evidence.map(item => item.id)), 'json'),
        `## ${labels.observations}`,
        literal(JSON.stringify(conversation.observations, null, 2), 'json'),
    ].join('\n\n');

    const url = URL.createObjectURL(new Blob([markdown], { type: 'text/markdown;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = `forever-atlas-advisor-${conversation.id}.md`;
    link.click();
    window.setTimeout(() => URL.revokeObjectURL(url), 1000);
};
