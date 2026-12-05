// Unlike the management commands, exchange routes carry secrets and never enter Arc's command pipeline.
const options = { method: 'POST', cache: 'no-store', redirect: 'error', mode: 'same-origin' } as const;

export const createPairingCode = async (): Promise<string> => {
    const response = await fetch('/api/security/pairing/code', options);
    if (!response.ok) throw new Error('Pairing code unavailable.');
    const body: { code?: unknown } = await response.json();
    if (typeof body.code !== 'string') throw new Error('Pairing code unavailable.');
    return body.code;
};

export const exchangePairingCode = async (name: string, code: string): Promise<number> => {
    const response = await fetch('/api/device-pairing', {
        ...options,
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ name, code }),
    });
    return response.status;
};
