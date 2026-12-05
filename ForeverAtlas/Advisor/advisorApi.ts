// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export enum ProviderKind { OpenAiCompatible = 1, Anthropic = 2, Ollama = 3 }

export const dataClasses = [
    { bit: 1, label: 'Characters — names, levels and observation freshness' },
    { bit: 2, label: 'Inventory — character names and bag/bank coverage, not item contents' },
    { bit: 4, label: 'Today — account totals and unknown or stale counts' },
    { bit: 8, label: 'Import history — source names, dates and character counts, not raw files' },
] as const;

export type Provider = { kind: ProviderKind; host: string; model: string; local: boolean };
export type AdvisorStatus = { provider: Provider | null; allowed: number };
export type Evidence = { id: string; tool: string; source: string; observation: unknown };
export type Preview = { id: string; expiresAt: string; question: string; evidence: Evidence[]; provider: Provider };
export type Answer = { answer: string; evidence: Evidence[]; assumptions: string[]; uncertainties: string[]; discardedCitations: number; unsupported: boolean };

class LocalRequestError extends Error {
    constructor(readonly status: number) { super('The local advisor request failed.'); }
}

async function request<T>(workspace: string, path: string, signal: AbortSignal, body?: object): Promise<T> {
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
                if (!(error instanceof LocalRequestError) || error.status !== 409 || attempt >= 20) throw error;
                await new Promise(resolve => window.setTimeout(resolve, 250));
            }
        }
    },
    configure: (workspace: string, body: { kind: ProviderKind; origin: string; model: string; apiKey?: string }, signal: AbortSignal) =>
        request<void>(workspace, '/provider', signal, body),
    disable: (workspace: string, signal: AbortSignal) => request<void>(workspace, '/disable', signal, {}),
    privacy: (workspace: string, allowed: number, signal: AbortSignal) => request<void>(workspace, '/privacy', signal, { allowed }),
    preview: (workspace: string, question: string, mask: number, signal: AbortSignal) =>
        request<Preview>(workspace, '/preview', signal, { question, dataClasses: mask }),
    ask: (workspace: string, previewId: string, signal: AbortSignal) => request<Answer>(workspace, '/ask', signal, { previewId, consent: true }),
};

export const advisorFailure = (error: unknown, fallback: string) => {
    if (!(error instanceof LocalRequestError)) return fallback;
    if (error.status === 403) return 'The advisor is only available from the app’s direct loopback address.';
    if (error.status === 409) return 'The settings changed or this preview expired. Refresh the settings or prepare a new preview.';
    if (error.status === 429) return 'The advisor is busy or has reached its request limit. Try again shortly.';
    if (error.status === 413) return 'This request is too large. Use a shorter question or fewer data classes.';
    return fallback;
};
