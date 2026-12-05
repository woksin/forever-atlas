// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const key = (workspaceId: string) => `forever-atlas.workspace-export-received.${workspaceId.toLowerCase()}`;

/** A browser-local receipt, not proof the player saved or still has the file. */
export const rememberWorkspaceExport = (workspaceId: string) => {
    try { localStorage.setItem(key(workspaceId), new Date().toISOString()); } catch { /* Download still works without storage. */ }
};

export const lastWorkspaceExport = (workspaceId: string | undefined): number | undefined => {
    if (!workspaceId) return undefined;
    try {
        const at = Date.parse(localStorage.getItem(key(workspaceId)) ?? '');
        return Number.isFinite(at) && at <= Date.now() ? at : undefined;
    } catch { return undefined; }
};
