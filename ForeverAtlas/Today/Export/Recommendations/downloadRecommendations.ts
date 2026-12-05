// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Downloads the unchanged MVC file response. Returns refusal reasons without creating a file. */
export const downloadRecommendations = async (
    request: { workspaceId: string; characterId: string; marketKey: string; characterKey: string },
    signal: AbortSignal
): Promise<string[]> => {
    const response = await fetch('/api/today/export/recommendations', {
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
            : ['Today refused the export. Check the selected character, market and local addon key.'];
    }
    if (response.status === 401 || response.status === 403) return ['You are not authorized to export recommendations.'];
    if (!response.ok) return [`Today could not export recommendations (HTTP ${response.status}).`];
    if (response.status !== 200 || response.headers.get('Content-Type')?.split(';')[0]?.trim() !== 'application/json') {
        return ['Today did not return a recommendations JSON file.'];
    }

    const file = await response.blob();
    if (signal.aborted) return [];
    if (file.size === 0) return ['Today returned an empty recommendations file.'];
    const url = URL.createObjectURL(file);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'recommendations.json';
    document.body.append(link);
    try {
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
    return [];
};
