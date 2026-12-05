// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { addonText } from '../addonText';

let exportLocale = 'en';

/** Sets the locale for the messages this module builds. The export form sets it before it starts a download. */
export const setAddonExportLocale = (locale: string | undefined) => { exportLocale = locale ?? 'en'; };

const fill = (template: string, values: Record<string, string | number>) => template.replace(/\{(\w+)\}/g, (match, name: string) => name in values ? String(values[name]) : match);

/** Downloads the unchanged MVC file response. Returns refusal reasons without creating a file. */
export const downloadAddonExport = async (
    endpoint: string,
    feature: string,
    dataset: string,
    refusal: string,
    request: object,
    signal: AbortSignal
): Promise<string[]> => {
    const { download: text } = addonText.forLocale(exportLocale);
    const response = await fetch(endpoint, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(request),
        mode: 'same-origin',
        redirect: 'error',
        cache: 'no-store',
        signal,
    });

    if (response.status === 422) {
        const reasons: unknown = await response.json().catch(() => undefined);
        return Array.isArray(reasons) && reasons.length > 0 && reasons.every((reason): reason is string => typeof reason === 'string')
            ? reasons
            : [refusal];
    }
    if (response.status === 401 || response.status === 403) return [fill(text.notAuthorized, { dataset })];
    if (!response.ok) return [fill(text.couldNotExport, { feature, dataset, status: response.status })];
    if (response.status !== 200 || response.headers.get('Content-Type')?.split(';')[0]?.trim() !== 'application/json') {
        return [fill(dataset === 'agenda' ? text.notJsonVowel : text.notJson, { feature, dataset })];
    }

    const file = await response.blob();
    if (signal.aborted) return [];
    if (file.size === 0) return [fill(text.emptyFile, { feature, dataset })];
    const url = URL.createObjectURL(file);
    const link = document.createElement('a');
    link.href = url;
    link.download = `${dataset}.json`;
    document.body.append(link);
    try {
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
    return [];
};
