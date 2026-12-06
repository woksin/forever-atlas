type Check = { statusClass: number | null; answered: boolean | null; checkedAt: string | null };
type ProbeRow = Check & { endpoint: string; namespace: string | null };
type BlizzardStatus = {
    probeEnabled: boolean;
    profileEnabled: boolean;
    probe: ProbeRow[];
    hasLink: boolean;
    canReadProfile: boolean;
};

type ProfileSuggestion = { characterId: string; name: string; level: number; source: 'Blizzard API'; observedAt: string };
export type ProfileReading = Check & { namespace: string; scope: 'wow.profile'; suggestions: ProfileSuggestion[] };
export type { BlizzardStatus, Check };

async function request<T>(path: string, signal: AbortSignal, method = 'GET', body?: object): Promise<T> {
    const response = await fetch(`/api/settings/blizzard${path}`, {
        method, signal, cache: 'no-store', redirect: 'error', referrerPolicy: 'origin',
        headers: {
            'X-Forever-Atlas-Request': '1',
            ...(body ? { 'Content-Type': 'application/json' } : {}),
        },
        body: body ? JSON.stringify(body) : undefined,
    });
    if (!response.ok) throw new Error('The local Blizzard integration request failed.');
    return response.status === 204 ? undefined as T : await response.json() as T;
}

export const profileApi = {
    status: (workspace: string | undefined, signal: AbortSignal) => request<BlizzardStatus>(
        workspace ? `/status?workspace=${encodeURIComponent(workspace)}` : '/status', signal),
    begin: (workspace: string, signal: AbortSignal) => request<{ authorizationUrl: string }>(`/${encodeURIComponent(workspace)}/link`, signal, 'POST', { accepted: true }),
    unlink: (workspace: string, signal: AbortSignal) => request<void>(`/${encodeURIComponent(workspace)}/link`, signal, 'DELETE'),
    suggestions: (workspace: string, signal: AbortSignal) => request<ProfileReading>(`/${encodeURIComponent(workspace)}/suggestions`, signal, 'POST'),
};
