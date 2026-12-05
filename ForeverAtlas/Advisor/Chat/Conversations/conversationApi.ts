// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Answer, Evidence, Provider, request } from '../../advisorApi';

export type ConversationSummary = { id: string; title: string | null; updatedAt: string | null };
export type Conversation = {
    id: string;
    title: string;
    question: string;
    observations: Evidence[];
    result: Answer;
    provider: Provider;
    consentedAt: string;
    answeredAt: string;
    updatedAt: string;
};

const path = (id: string) => `/conversations/${encodeURIComponent(id)}`;

export const conversationApi = {
    list: (workspace: string, signal: AbortSignal) => request<ConversationSummary[]>(workspace, '/conversations', signal),
    open: (workspace: string, id: string, signal: AbortSignal) => request<Conversation>(workspace, path(id), signal),
    rename: (workspace: string, id: string, title: string, signal: AbortSignal) =>
        request<ConversationSummary>(workspace, `${path(id)}/rename`, signal, { title }),
    delete: (workspace: string, id: string, signal: AbortSignal) => request<void>(workspace, `${path(id)}/delete`, signal, {}),
};
