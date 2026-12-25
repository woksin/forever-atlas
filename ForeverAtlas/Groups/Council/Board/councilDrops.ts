export type CouncilDropStatus = 'open' | 'decided' | 'skipped';

/** One dropped item. Two copies of an item are two drops, so a drop is only ever found by its key. */
export interface CouncilDrop { key: number; itemId: number; status: CouncilDropStatus }

/** Keys are never reused, so a decision that finishes late cannot mark a drop added after the list was cleared. */
export interface CouncilDrops { drops: CouncilDrop[]; currentKey?: number; nextKey: number }

interface PastedItem { text: string; itemId?: number }

export const maxCouncilDrops = 40;
export const noCouncilDrops: CouncilDrops = { drops: [], nextKey: 1 };

// The same link and itemstring forms as the shared paste resolver accepts. Link captions may contain commas and spaces.
const itemLink = /(?:\|c[0-9a-f]{8})?\|Hitem:(\d+)(?::-?\d*)*\|h\[[^|]*\]\|h(?:\|r)?/gi;
const itemString = /^item:(\d+)(?::-?\d*)*$/i;

export const readCouncilItem = (input: string): number | undefined => {
    const text = input.trim();
    let candidate = itemString.exec(text)?.[1] ?? text;
    if (!/^\d+$/.test(candidate)) {
        try {
            const url = new URL(text);
            if (!['https:', 'http:'].includes(url.protocol) || !['wowhead.com', 'www.wowhead.com'].includes(url.hostname) || url.username || url.password || url.port) return undefined;
            candidate = /(?:^|\/)item=(\d+)(?:\/|$)/.exec(url.pathname)?.[1] ?? url.searchParams.get('item') ?? '';
        } catch { return undefined; }
    }
    const item = Number(candidate);
    return /^\d+$/.test(candidate) && item > 0 && item <= 2147483647 ? item : undefined;
};

/** Reads space-separated items. A number inside other words, such as "Blade of 1000 Truths", is not an item ID. */
const readWords = (segment: string): PastedItem[] => {
    const items: PastedItem[] = [];
    let words: string[] = [];
    const endWords = () => {
        if (words.every(word => /^\d+$/.test(word))) items.push(...words.map(text => ({ text, itemId: readCouncilItem(text) })));
        else items.push({ text: words.join(' ') });
        words = [];
    };
    for (const word of segment.split(/\s+/).filter(Boolean)) {
        const itemId = /^\d+$/.test(word) ? undefined : readCouncilItem(word);
        if (itemId === undefined) { words.push(word); continue; }
        endWords();
        items.push({ text: word, itemId });
    }
    endWords();
    return items;
};

const readPastedItems = (input: string): PastedItem[] => {
    const items: PastedItem[] = [];
    const readPlain = (text: string) => { for (const segment of text.split(/[\r\n,]+/)) items.push(...readWords(segment)); };
    let end = 0;
    for (const link of input.matchAll(itemLink)) {
        readPlain(input.slice(end, link.index));
        items.push({ text: link[0], itemId: readCouncilItem(link[1]) });
        end = link.index + link[0].length;
    }
    readPlain(input.slice(end));
    return items;
};

const currentDrop = ({ drops, currentKey }: CouncilDrops) => drops.find(drop => drop.key === currentKey);

const withStatus = (queue: CouncilDrops, key: number | undefined, status: CouncilDropStatus): CouncilDrops =>
    ({ ...queue, drops: queue.drops.map(drop => drop.key === key ? { ...drop, status } : drop) });

/**
 * Appends pasted items. A single item opens at once; several open only when no open drop is being discussed.
 * Text that is not an item and items beyond the limit are returned, never dropped.
 */
export const addCouncilDrops = (queue: CouncilDrops, input: string): { queue: CouncilDrops; unread: string[]; overLimit: string[] } => {
    const items = readPastedItems(input);
    const readable = items.filter((item): item is Required<PastedItem> => item.itemId !== undefined);
    const room = maxCouncilDrops - queue.drops.length;
    const added = readable.slice(0, room).map(({ itemId }, index): CouncilDrop => ({ key: queue.nextKey + index, itemId, status: 'open' }));
    const opensAdded = added.length > 0 && (added.length === 1 || currentDrop(queue)?.status !== 'open');
    return {
        queue: {
            drops: [...queue.drops, ...added],
            currentKey: opensAdded ? added[0].key : queue.currentKey,
            nextKey: queue.nextKey + added.length,
        },
        unread: items.filter(item => item.itemId === undefined).map(item => item.text),
        overLimit: readable.slice(room).map(item => item.text),
    };
};

/** Makes a drop current. Choosing a skipped drop reopens it; a decided drop stays decided. */
export const openCouncilDrop = (queue: CouncilDrops, key: number): CouncilDrops => {
    const opened = { ...queue, currentKey: key };
    return currentDrop(opened)?.status === 'skipped' ? withStatus(opened, key, 'open') : opened;
};

/** Opens the item's drop, preferring an open one, then a skipped one; adds it when it is not on the list and there is room. */
export const chooseCouncilItem = (queue: CouncilDrops, itemId: number): { queue: CouncilDrops; full: boolean } => {
    const listed = (['open', 'skipped', 'decided'] as const)
        .flatMap(status => queue.drops.filter(drop => drop.itemId === itemId && drop.status === status))[0];
    if (listed) return { queue: openCouncilDrop(queue, listed.key), full: false };
    if (queue.drops.length >= maxCouncilDrops) return { queue, full: true };
    const added: CouncilDrop = { key: queue.nextKey, itemId, status: 'open' };
    return { queue: { drops: [...queue.drops, added], currentKey: added.key, nextKey: added.key + 1 }, full: false };
};

export const skipCouncilDrop = (queue: CouncilDrops): CouncilDrops =>
    currentDrop(queue)?.status === 'open' ? withStatus(queue, queue.currentKey, 'skipped') : queue;

export const decideCouncilDrop = (queue: CouncilDrops, key: number): CouncilDrops => withStatus(queue, key, 'decided');

/** The next open drop after the current one, wrapping round; undefined when no other drop is open. */
export const nextCouncilDrop = ({ drops, currentKey }: CouncilDrops): CouncilDrop | undefined => {
    const index = drops.findIndex(drop => drop.key === currentKey);
    return [...drops.slice(index + 1), ...drops.slice(0, Math.max(index, 0))].find(drop => drop.status === 'open');
};

export const clearCouncilDrops = ({ nextKey }: CouncilDrops): CouncilDrops => ({ drops: [], nextKey });
