// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type SupportBundle = { text: string; bytes: Uint8Array; recorded: boolean };

const options = { cache: 'no-store', redirect: 'error', mode: 'same-origin' } as const;

/** The bundle request was refused; the page words the message for the active language. */
export class BundleRequestError extends Error {
    constructor(readonly status: number) {
        super(`The support bundle could not be built (HTTP ${status}).`);
    }
}

/** Health checks as the server redacted them. */
export const readHealth = async (signal: AbortSignal): Promise<Record<string, unknown>> => {
    const response = await fetch('/api/diagnostics/health', { ...options, signal });
    if (!response.ok) throw new Error(`Diagnostics health failed (HTTP ${response.status}).`);
    return await response.json() as Record<string, unknown>;
};

/** Fetches the exact bundle bytes once; the preview and the saved file are both made from these bytes. */
export const buildBundle = async (signal: AbortSignal, crashReports: string[] = []): Promise<SupportBundle> => {
    const query = new URLSearchParams();
    crashReports.forEach(id => query.append('crashReport', id));
    const url = '/api/diagnostics/bundle' + (query.size ? `?${query}` : '');
    const response = await fetch(url, { ...options, method: 'POST', signal });
    if (!response.ok) throw new BundleRequestError(response.status);
    const bytes = new Uint8Array(await response.arrayBuffer());
    return { bytes, text: new TextDecoder().decode(bytes), recorded: response.headers.get('X-Diagnostics-Recorded') === 'true' };
};

/** Saves the previewed bytes locally without another request. */
export const saveBundle = async (bundle: SupportBundle): Promise<void> =>
    saveDiagnosticsFile(bundle.bytes as BlobPart, 'forever-atlas-support-bundle.json');

export const saveDiagnosticsFile = (payload: BlobPart, filename: string): void => {
    const url = URL.createObjectURL(new Blob([payload], { type: 'application/json' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.append(link);
    try {
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
