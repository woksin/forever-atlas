// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const reports = (workspaceId: string) => `/api/workspaces/${encodeURIComponent(workspaceId)}/reports`;

export const ledgerCsvHref = (workspaceId: string, characterId?: string) => {
    const query = characterId ? `?characterId=${encodeURIComponent(characterId)}` : '';
    return `${reports(workspaceId)}/ledger.csv${query}`;
};

export const farmSessionsCsvHref = (workspaceId: string) => `${reports(workspaceId)}/farm-sessions.csv`;
