// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const reports = (workspaceId: string) => `/api/workspaces/${encodeURIComponent(workspaceId)}/reports`;

export const ledgerCsvHref = (workspaceId: string, characterId?: string, ruleset?: string) => {
    const params = new URLSearchParams();
    if (characterId) params.set('characterId', characterId);
    if (ruleset) params.set('ruleset', ruleset);
    const query = params.toString();
    return `${reports(workspaceId)}/ledger.csv${query ? `?${query}` : ''}`;
};

export const farmSessionsCsvHref = (workspaceId: string) => `${reports(workspaceId)}/farm-sessions.csv`;
