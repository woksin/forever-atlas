// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const addons = ['WeakAuras', 'Plater', 'DBM', 'BigWigs'] as const;
export type AddonSetupDetails = {
    name: string;
    addon: typeof addons[number];
    classTag?: string;
    roleTag?: string;
    profileName?: string;
    notes?: string;
    importString?: string;
};
export type AddonSetupEntry = { id: string; revision: string | null; details: AddonSetupDetails };

export async function setupVaultRequest(workspaceId: string, signal: AbortSignal, method: string, path = '', body?: object): Promise<Response> {
    const result = await fetch(`/api/settings/setup-vault/${encodeURIComponent(workspaceId)}${path}`, {
        method, signal, cache: 'no-store', redirect: 'error', referrerPolicy: 'origin',
        headers: { 'X-Forever-Atlas-Request': '1', ...(body ? { 'Content-Type': 'application/json' } : {}) },
        body: body ? JSON.stringify(body) : undefined,
    });
    if (!result.ok) throw new Error('Setup vault request failed.');
    return result;
}
