const credentialPath = (workspace: string) => `/api/workspaces/${encodeURIComponent(workspace)}/connector-cleanup-credential`;

export const issueConnectorCredential = async (workspace: string): Promise<string | null> => {
    const response = await fetch(credentialPath(workspace), { method: 'POST', cache: 'no-store' });
    if (!response.ok) return null;
    const body: unknown = await response.json();
    return typeof body === 'object' && body !== null && 'credential' in body &&
        typeof body.credential === 'string' && /^[0-9a-f]{64}$/i.test(body.credential) ? body.credential : null;
};

export const revokeConnectorCredential = async (workspace: string): Promise<boolean> =>
    (await fetch(credentialPath(workspace), { method: 'DELETE', cache: 'no-store' })).status === 204;
