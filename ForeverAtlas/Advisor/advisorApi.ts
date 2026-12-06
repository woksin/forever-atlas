// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export enum ProviderKind { OpenAiCompatible = 1, Anthropic = 2, Ollama = 3, LocalOpenAiCompatible = 4 }

export const dataClasses = [
    { bit: 1, key: 'characters' },
    { bit: 2, key: 'inventory' },
    { bit: 4, key: 'today' },
    { bit: 8, key: 'imports' },
    { bit: 16, key: 'namesAndText' },
    { bit: 32, key: 'todayPlan' },
] as const;

export type Provider = { kind: ProviderKind; host: string; model: string; local: boolean };
export type ConsentTarget = Pick<Provider, 'kind' | 'host'> & { configurationRevision: string };
export type AdvisorStatus = { provider: Provider | null; configurationRevision: string | null; allowed: number; consent: { host: string; consentedAt: string } | null; consentRequired: boolean; remainingToday: number };
export type Evidence = { id: string; tool: string; source: string; observation: unknown; localAliases?: Record<string, string> | null; localLink?: string | null; localSource?: string | null };
export type Preview = { id: string; expiresAt: string; question: string; evidence: Evidence[]; providerInput: string; provider: Provider };
export type Answer = { answer: string; evidence: Evidence[]; assumptions: string[]; uncertainties: string[]; discardedCitations: number; unsupported: boolean; inputTokens?: number | null; outputTokens?: number | null; conversationSaved?: boolean };

class LocalRequestError extends Error {
    constructor(readonly status: number) { super('The local advisor request failed.'); }
}

export async function request<T>(workspace: string, path: string, signal: AbortSignal, body?: object): Promise<T> {
    const base = `/api/advisor/${encodeURIComponent(workspace)}`;
    const response = await fetch(`${base}${path}`, {
        signal, cache: 'no-store', redirect: 'error',
        ...(body === undefined ? {} : { method: 'POST', body: JSON.stringify(body), headers: { 'Content-Type': 'application/json' } }),
    });
    if (!response.ok) throw new LocalRequestError(response.status);
    if (response.status === 202 || response.status === 204) return undefined as T;
    return await response.json() as T;
}

export const advisorApi = {
    status: async (workspace: string, signal: AbortSignal) => {
        for (let attempt = 0; ; attempt++) {
            signal.throwIfAborted();
            try { return await request<AdvisorStatus>(workspace, '', signal); }
            catch (error) {
                if (!(error instanceof LocalRequestError) || (error.status !== 409 && error.status !== 429) || attempt >= 20) throw error;
                await new Promise(resolve => window.setTimeout(resolve, 250));
            }
        }
    },
    configure: (workspace: string, body: { kind: ProviderKind; origin: string; model: string; apiKey?: string }, signal: AbortSignal) =>
        request<void>(workspace, '/provider', signal, body),
    disable: (workspace: string, signal: AbortSignal) => request<void>(workspace, '/disable', signal, {}),
    privacy: (workspace: string, allowed: number, signal: AbortSignal) => request<void>(workspace, '/privacy', signal, { allowed }),
    consent: (workspace: string, target: ConsentTarget, signal: AbortSignal) => request<void>(workspace, '/consent', signal, { ...target, acknowledged: true }),
    revoke: (workspace: string, signal: AbortSignal) => request<void>(workspace, '/revoke', signal, {}),
    preview: (workspace: string, question: string, mask: number, signal: AbortSignal) =>
        request<Preview>(workspace, '/preview', signal, { question, dataClasses: mask }),
    ask: (workspace: string, previewId: string, saveConversation: boolean, signal: AbortSignal) =>
        request<Answer>(workspace, '/ask', signal, { previewId, consent: true, saveConversation }),
};

export type AdvisorFailureMessages = { loopback: string; changed: string; busy: string; tooLarge: string; consentRequired: string };

export const advisorFailure = (error: unknown, fallback: string, messages: AdvisorFailureMessages) => {
    if (!(error instanceof LocalRequestError)) return fallback;
    if (error.status === 403) return messages.loopback;
    if (error.status === 409) return messages.changed;
    if (error.status === 428) return messages.consentRequired;
    if (error.status === 429) return messages.busy;
    if (error.status === 413) return messages.tooLarge;
    return fallback;
};
