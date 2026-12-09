export type ChatDirection = 'WTS' | 'WTB';

export const defaultChatLimit = 255;
const limitKey = 'forever-atlas.trade-chat.max-bytes';

export const chatLimit = (value: string): number | undefined => {
    if (!/^\d{1,4}$/.test(value)) return undefined;
    const limit = Number(value);
    return limit >= 16 && limit <= 1024 ? limit : undefined;
};

export const readChatLimit = (): string => {
    try {
        return String(chatLimit(localStorage.getItem(limitKey) ?? '') ?? defaultChatLimit);
    } catch {
        return String(defaultChatLimit);
    }
};

export const rememberChatLimit = (limit: number) => {
    try {
        localStorage.setItem(limitKey, String(limit));
    } catch {
        // The current limit still applies when the browser disables storage.
    }
};

export const chatItemName = (name: string): string => name.replace(/[\p{Cc}\p{Cf}\p{Z}\s|;]+/gu, ' ').trim();

export const chatMoney = (value: number): string => {
    const gold = Math.floor(value / 10000);
    const silver = Math.floor(value % 10000 / 100);
    const copper = value % 100;
    return [gold ? `${gold}g` : '', silver ? `${silver}s` : '', copper ? `${copper}c` : ''].join('');
};

/** Keep entries intact and repeat the direction on every line. An overlong single entry remains an error. */
export const splitChatLines = (direction: ChatDirection, entries: readonly string[], limit: number) => {
    const encoder = new TextEncoder();
    const bytes = (line: string) => encoder.encode(line).length;
    const lines: string[] = [];
    const tooLong: number[] = [];
    const prefix = `${direction} `;
    let line = prefix;
    for (const [index, entry] of entries.entries()) {
        if (bytes(prefix + entry) > limit) {
            tooLong.push(index);
            continue;
        }
        const candidate = line === prefix ? prefix + entry : `${line}; ${entry}`;
        if (bytes(candidate) <= limit) line = candidate;
        else {
            lines.push(line);
            line = prefix + entry;
        }
    }
    if (line !== prefix) lines.push(line);
    return { lines, tooLong };
};
