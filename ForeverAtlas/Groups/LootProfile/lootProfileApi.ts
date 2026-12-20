const sections = ['identity', 'equipped', 'targets', 'upgradeDeltas', 'simDelta', 'wins', 'attendance', 'validity'] as const;

export type LootProfileSection = typeof sections[number];
export type LootProfileSelection = Record<LootProfileSection, boolean>;
export const lootProfileSections = sections;

interface LootProfileRequest {
    workspaceId: string;
    characterId: string;
    selection: LootProfileSelection;
    simDelta: number | null;
    validUntil: string;
    winsWeeks: number;
}

/** The response is the file itself; the preview and download use the exact same JSON. */
export const previewLootProfile = async ({ workspaceId, characterId, selection, simDelta, validUntil, winsWeeks }: LootProfileRequest,
    signal: AbortSignal): Promise<string> => {
    const response = await fetch('/api/groups/loot-profile/export', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        mode: 'same-origin',
        redirect: 'error',
        cache: 'no-store',
        signal,
        body: JSON.stringify({
            workspaceId, characterId, ...selection,
            simDelta: selection.simDelta ? simDelta : null,
            validUntil: selection.validity ? validUntil : null,
            winsWeeks: selection.wins ? winsWeeks : null,
        }),
    });
    if (!response.ok || !response.headers.get('Content-Type')?.startsWith('application/json')) throw new Error('Could not prepare loot profile');
    return await response.text();
};

export const saveLootProfile = (json: string) => {
    const url = URL.createObjectURL(new Blob([json], { type: 'application/json;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'forever-atlas-loot-profile.json';
    document.body.append(link);
    try {
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
};
