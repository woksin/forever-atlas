// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Local as ReadCrashReports } from './Reports/Reports';

export type BrowserCrashSource = 'react' | 'window-error' | 'unhandled-rejection';

const route = '/api/diagnostics/crashes';
const loopbackHosts = new Set(['localhost', '127.0.0.1', '[::1]']);
const options = { cache: 'no-store', redirect: 'error', mode: 'same-origin' } as const;

const readPreference = async (): Promise<boolean> => {
    const result = await new ReadCrashReports().perform();
    return result.isSuccess && result.data?.enabled === true;
};

export const recordBrowserCrash = async (source: BrowserCrashSource, category: () => string): Promise<void> => {
    if (!loopbackHosts.has(window.location.hostname) || !await readPreference()) return;
    const response = await fetch(route, {
        ...options,
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ source, category: category() }),
    });
    if (!response.ok) throw new Error(`Diagnostics: HTTP ${response.status}`);
};
