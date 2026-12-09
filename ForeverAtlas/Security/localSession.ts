// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const requestHeader = 'X-Forever-Atlas-Request';
const localOptions = { credentials: 'same-origin', redirect: 'error', referrerPolicy: 'origin' } as const;
const appApi = /^\/(?:api|\.cratis)(?:\/|$)/i;

const protectedFetch = (fetch: typeof window.fetch): typeof window.fetch => (input, init) => {
    const request = input instanceof Request ? input : undefined;
    const url = new URL(request?.url ?? String(input), window.location.href);
    if (url.origin !== window.location.origin || !appApi.test(url.pathname)) return fetch(input, init);

    const method = init?.method ?? request?.method ?? 'GET';
    const read = ['GET', 'HEAD'].includes(method.toUpperCase());
    const headers = new Headers(init?.headers ?? request?.headers);
    headers.set(requestHeader, '1');
    // The document policy is no-referrer; send only this app's origin on protected requests.
    const options = { ...init, ...localOptions, headers };
    return fetch(input, read ? { ...options, cache: 'no-store' } : options);
};

let onDirectLoopback = false;
let onHostCode = false;
export const hasHostCodeSession = (): boolean => onHostCode;
export const hasDirectLoopbackSession = (): boolean => onDirectLoopback;

/** Applies the CSRF contract to same-origin API calls and reports whether the LAN device must pair. */
export const initializeLocalSession = async (): Promise<boolean> => {
    const fetch = window.fetch.bind(window);
    window.fetch = protectedFetch(fetch);
    try {
        const response = await fetch('/api/local-session', {
            ...localOptions, headers: { [requestHeader]: '1' }, cache: 'no-store', signal: AbortSignal.timeout(5000),
        });
        onHostCode = response.headers.get('X-Forever-Atlas-Owner-Mode') === 'host-code';
        onDirectLoopback = response.headers.get('X-Forever-Atlas-Loopback') === '1';
        return response.status === 401;
    } catch {
        // Still render the UI so a disconnected dev backend is diagnosable. Protected routes fail closed.
        return false;
    }
};
