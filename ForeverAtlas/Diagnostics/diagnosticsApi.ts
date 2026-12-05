// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export type SupportBundle = { text: string; bytes: Uint8Array; rulesetVersion: string };

const options = { cache: 'no-store', redirect: 'error', mode: 'same-origin' } as const;

/** Health checks as the server redacted them. */
export const readHealth = async (signal: AbortSignal): Promise<Record<string, unknown>> => {
    const response = await fetch('/api/diagnostics/health', { ...options, signal });
    if (!response.ok) throw new Error(`Diagnostics health failed (HTTP ${response.status}).`);
    return await response.json() as Record<string, unknown>;
};

/** Fetches the exact bundle bytes once; the preview and the saved file are both made from these bytes. */
export const buildBundle = async (signal: AbortSignal): Promise<SupportBundle> => {
    const response = await fetch('/api/diagnostics/bundle', { ...options, signal });
    if (!response.ok) throw new Error(`The support bundle could not be built (HTTP ${response.status}).`);
    const bytes = new Uint8Array(await response.arrayBuffer());
    return { bytes, text: new TextDecoder().decode(bytes), rulesetVersion: response.headers.get('X-Redaction-Ruleset-Version') ?? '' };
};

/** Saves the previewed bytes locally, then records only their size and the ruleset version. */
export const saveBundle = async (bundle: SupportBundle, signal: AbortSignal): Promise<void> => {
    const url = URL.createObjectURL(new Blob([bundle.bytes as BlobPart], { type: 'application/json' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'forever-atlas-support-bundle.json';
    document.body.append(link);
    try {
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }

    const response = await fetch('/api/diagnostics/bundle/recording', {
        ...options, signal, method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ size: bundle.bytes.length, rulesetVersion: bundle.rulesetVersion }),
    });
    if (!response.ok) throw new Error(`The bundle was saved but could not be recorded (HTTP ${response.status}).`);
};
