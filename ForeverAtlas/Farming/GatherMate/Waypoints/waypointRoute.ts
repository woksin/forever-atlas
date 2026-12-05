// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

// Integer units of 1/10,000 of the map, as recorded by GatherMate2.
export type MapPoint = Readonly<{ x: number; y: number }>;
export type RouteRequest = Readonly<{ mapId: number; points: readonly MapPoint[]; startIndex: number }>;

export const decodeCoordinate = (packed: number): MapPoint => ({
    x: Math.floor(packed / 1_000_000),
    y: Math.floor((packed % 1_000_000) / 100),
});

export const mapPercent = (coordinate: number) => (coordinate / 100).toFixed(2);

const closestSlot = (from: MapPoint, points: readonly MapPoint[], remaining: readonly number[]) => {
    let best = 0;
    let bestDistance = Infinity;
    for (let slot = 0; slot < remaining.length; slot++) {
        const candidate = points[remaining[slot]];
        const dx = from.x - candidate.x;
        const dy = from.y - candidate.y;
        const distance = dx * dx + dy * dy;
        if (distance > bestDistance) continue;
        if (distance === bestDistance && remaining[slot] >= remaining[best]) continue;
        best = slot;
        bestDistance = distance;
    }
    return best;
};

export const waypointLines = ({ mapId, points, startIndex }: RouteRequest) => {
    const remaining = points.map((_, index) => index);
    const lines: string[] = [];
    let slot = startIndex;
    while (remaining.length > 0) {
        const point = points[remaining[slot]];
        lines.push(`/way #${mapId} ${mapPercent(point.x)} ${mapPercent(point.y)} Atlas ${lines.length + 1}`);
        remaining[slot] = remaining[remaining.length - 1];
        remaining.pop();
        slot = closestSlot(point, points, remaining);
    }
    return lines;
};

// The generated text is ASCII. Budget two bytes per line break even when copying LF.
const macroByteBudget = 240;

export const macroChunks = (lines: readonly string[]) => {
    const chunks: string[] = [];
    let chunk: string[] = [];
    let bytes = 0;
    for (const line of lines) {
        const lineBudget = line.length + 2;
        if (bytes + lineBudget > macroByteBudget) {
            chunks.push(chunk.join('\n'));
            chunk = [];
            bytes = 0;
        }
        chunk.push(line);
        bytes += lineBudget;
    }
    if (chunk.length > 0) chunks.push(chunk.join('\n'));
    return chunks;
};
