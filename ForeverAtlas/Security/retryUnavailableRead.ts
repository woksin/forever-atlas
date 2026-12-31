// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const maxRetries = 4;
const retryBudget = 12_000;

export type ReadRetryTiming = {
    now: () => number;
    wait: (milliseconds: number, signal?: AbortSignal) => Promise<void>;
};

const wait: ReadRetryTiming['wait'] = (milliseconds, signal) => new Promise((resolve, reject) => {
    const abort = () => {
        clearTimeout(timer);
        reject(signal?.reason);
    };
    const timer = setTimeout(() => {
        signal?.removeEventListener('abort', abort);
        resolve();
    }, milliseconds);
    signal?.addEventListener('abort', abort, { once: true });
});

const delayFor = (response: Response, now: number): number => {
    const after = response.headers.get('Retry-After')?.trim();
    if (!after) return NaN;
    return /^\d+$/.test(after) ? Number(after) * 1000 : Math.max(0, Date.parse(after) - now);
};

/** Retries only explicitly retryable HTTP responses to a safe read. The supplied read retains its original options. */
export const retryUnavailableRead = async (
    read: () => Promise<Response>,
    signal?: AbortSignal,
    timing: ReadRetryTiming = { now: Date.now, wait },
): Promise<Response> => {
    const deadline = timing.now() + retryBudget;
    let response = await read();
    for (let retries = 0; retries < maxRetries && response.status === 503; retries++) {
        const now = timing.now();
        const delay = delayFor(response, now);
        if (!Number.isFinite(delay) || now + delay > deadline) break;
        signal?.throwIfAborted();
        await timing.wait(delay, signal);
        signal?.throwIfAborted();
        if (timing.now() > deadline) break;
        response = await read();
    }
    return response;
};
