const maxDepth = 64;
const maxNodes = 2_000_000;
const maxEntries = 100_000;
const maxStringBytes = 64 * 1024;

/** Checks the size-capped browser file before forwarding any account snapshot to the app. */
export const withinPortableJsonLimits = (root: unknown): boolean => {
    const encoder = new TextEncoder();
    let nodes = 0;
    const withinStringLimit = (text: string) => text.length <= maxStringBytes / 3 || encoder.encode(text).length <= maxStringBytes;
    const visit = (value: unknown, depth: number): boolean => {
        if (++nodes > maxNodes) return false;
        if (typeof value === 'string') return withinStringLimit(value);
        if (typeof value !== 'object' || value === null) return true;
        if (depth >= maxDepth) return false;
        if (Array.isArray(value)) return value.length <= maxEntries && value.every(row => visit(row, depth + 1));
        const entries = Object.entries(value);
        return entries.length <= maxEntries && entries.every(([key, child]) => withinStringLimit(key) && visit(child, depth + 1));
    };
    return visit(root, 0);
};
