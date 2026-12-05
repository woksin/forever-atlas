// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type Proposal = {
    id: string;
    tool: string;
    arguments: string;
    clientGrantId: string;
    proposedAt: number;
    expiresAt: number;
    decidedAt: number | null;
    approved: boolean | null;
};

type ProposalPage = { enabled: boolean; proposals: Proposal[]; hasMore: boolean };

async function request(workspace: string, path: string, signal: AbortSignal, body?: object) {
    const response = await fetch(`/api/advisor/${encodeURIComponent(workspace)}/proposals${path}`, {
        signal, cache: 'no-store', redirect: 'error',
        ...(body === undefined ? {} : { method: 'POST', body: JSON.stringify(body), headers: { 'Content-Type': 'application/json' } }),
    });
    if (response.status === 403) throw new Error('Assistant proposals are only available from the app’s direct loopback address.');
    if (response.status === 409) throw new Error('The change was not accepted. The proposal may no longer be pending, or the action may no longer be valid.');
    if (!response.ok) throw new Error('Could not complete the assistant proposals request.');
    return response;
}

export const proposalInboxApi = {
    list: async (workspace: string, decided: boolean, page: number, signal: AbortSignal) =>
        (await request(workspace, `?decided=${decided}&page=${page}`, signal)).json() as Promise<ProposalPage>,
    setEnabled: (workspace: string, enabled: boolean, signal: AbortSignal) => request(workspace, '/settings', signal, { enabled }),
    decide: (workspace: string, id: string, approve: boolean, signal: AbortSignal) =>
        request(workspace, `/${encodeURIComponent(id)}/${approve ? 'approve' : 'reject'}`, signal, {}),
};
