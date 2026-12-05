// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type BrowserCrashSource = 'react' | 'window-error' | 'unhandled-rejection';
export type CrashReport = { id: string; source: 'server' | BrowserCrashSource; capturedAt: string; text: string };
export type CrashReports = { enabled: boolean; reports: CrashReport[] };

const route = '/api/diagnostics/crashes';
const loopbackHosts = new Set(['localhost', '127.0.0.1', '[::1]']);
const options = { cache: 'no-store', redirect: 'error', mode: 'same-origin' } as const;

const request = async (path: string, init?: RequestInit): Promise<Response> => {
    const response = await fetch(`${route}${path}`, { ...options, ...init });
    if (!response.ok) throw new Error(`Diagnostics: HTTP ${response.status}`);
    return response;
};

const json = (method: string, body: unknown): RequestInit => ({
    method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body),
});

export const readCrashReports = async (signal?: AbortSignal): Promise<CrashReports> =>
    await (await request('', { signal })).json() as CrashReports;

export const setCrashReporting = async (enabled: boolean): Promise<void> => {
    await request('/preference', json('PUT', { enabled }));
};

export const deleteCrashReports = async (id?: string): Promise<void> => {
    await request(id === undefined ? '' : `/${encodeURIComponent(id)}`, { method: 'DELETE' });
};

const readPreference = async (): Promise<boolean> => {
    const { enabled } = await (await request('/preference')).json() as { enabled: boolean };
    return enabled === true;
};

export const recordBrowserCrash = async (source: BrowserCrashSource, category: () => string): Promise<void> => {
    if (loopbackHosts.has(window.location.hostname) && await readPreference()) {
        await request('', json('POST', { source, category: category() }));
    }
};
