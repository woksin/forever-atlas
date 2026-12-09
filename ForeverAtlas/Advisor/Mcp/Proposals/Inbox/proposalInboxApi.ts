// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type Proposal = {
    id: string;
    revision: string;
    tool: string;
    arguments: string;
    clientGrantId: string;
    proposedAt: number;
    expiresAt: number;
    decidedAt: number | null;
    approved: boolean | null;
};

type ProposalPage = { enabled: boolean; proposals: Proposal[]; hasMore: boolean };

/** A refused or failed proposals request; the screen chooses the localized message. */
export class ProposalRequestError extends Error {
    constructor(readonly status: number) { super('The assistant proposals request failed.'); }
}

async function request(workspace: string, path: string, signal: AbortSignal, body?: object) {
    const response = await fetch(`/api/advisor/${encodeURIComponent(workspace)}/proposals${path}`, {
        signal, cache: 'no-store', redirect: 'error',
        ...(body === undefined ? {} : { method: 'POST', body: JSON.stringify(body), headers: { 'Content-Type': 'application/json' } }),
    });
    if (!response.ok) throw new ProposalRequestError(response.status);
    return response;
}

export const proposalInboxApi = {
    list: async (workspace: string, decided: boolean, page: number, signal: AbortSignal) =>
        (await request(workspace, `?decided=${decided}&page=${page}`, signal)).json() as Promise<ProposalPage>,
    setEnabled: (workspace: string, enabled: boolean, signal: AbortSignal) => request(workspace, '/settings', signal, { enabled }),
    decide: (workspace: string, proposal: Proposal, approve: boolean, signal: AbortSignal) =>
        request(workspace, `/${encodeURIComponent(proposal.id)}/${approve ? 'approve' : 'reject'}`, signal, { revision: proposal.revision }),
};
