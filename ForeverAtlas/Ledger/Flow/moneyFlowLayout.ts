// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { LedgerFlowEdge, LedgerFlowNode } from './Flow';
import { LedgerFlowNodeKind } from './LedgerFlowNodeKind';

type Column = 'income' | 'character' | 'expense';
interface NodeTrack {
    node: LedgerFlowNode;
    column: Column;
    x: number;
    y: number;
    height: number;
    incoming: number;
    outgoing: number;
    copper: number;
}

export const flowWidth = 920;
export const nodeWidth = 12;
const columns = { income: 184, character: 454, expense: 724 } as const;
const top = 46;
const nodeGap = 36;
const flowPixels = 250;

const columnOf = (node: LedgerFlowNode): Column => node.kind === LedgerFlowNodeKind.income ? 'income'
    : node.kind === LedgerFlowNodeKind.expense ? 'expense' : 'character';

/** Allocate proportional stroke widths and separate slots on the input and output side of each node. */
const tracks = (edges: readonly LedgerFlowEdge[]) => {
    const nodes = new Map<string, NodeTrack>();
    const track = (node: LedgerFlowNode) => {
        const existing = nodes.get(node.key);
        if (existing) return existing;
        const column = columnOf(node);
        const created = { node, column, x: columns[column], y: 0, height: 0, incoming: 0, outgoing: 0, copper: 0 };
        nodes.set(node.key, created);
        return created;
    };
    const total = edges.reduce((sum, edge) => sum + edge.copper, 0);
    const bands = edges.map(edge => {
        const from = track(edge.from);
        const to = track(edge.to);
        const stroke = Math.max(2, total > 0 ? flowPixels * edge.copper / total : 0);
        const transfer = from.column === 'character' && to.column === 'character';
        from.copper += edge.copper;
        to.copper += edge.copper;
        from.outgoing += stroke;
        if (transfer) to.outgoing += stroke;
        else to.incoming += stroke;
        return { edge, from, to, stroke, transfer };
    });
    return { nodes: [...nodes.values()], bands };
};

export const layoutMoneyFlow = (edges: readonly LedgerFlowEdge[]) => {
    const { nodes, bands } = tracks(edges);
    const ends = { income: top, character: top, expense: top };
    for (const node of nodes) {
        node.height = Math.max(4, node.incoming, node.outgoing);
        node.y = ends[node.column];
        node.incoming = node.y + (node.height - node.incoming) / 2;
        node.outgoing = node.y + (node.height - node.outgoing) / 2;
        ends[node.column] += node.height + nodeGap;
    }
    return {
        nodes,
        height: Math.max(160, ...Object.values(ends)),
        bands: bands.map(({ edge, from, to, stroke, transfer }) => {
            const x1 = from.x + nodeWidth;
            const y1 = from.outgoing + stroke / 2;
            from.outgoing += stroke;
            const x2 = transfer ? to.x + nodeWidth : to.x;
            const y2 = (transfer ? to.outgoing : to.incoming) + stroke / 2;
            if (transfer) to.outgoing += stroke;
            else to.incoming += stroke;
            const bend = transfer ? x2 + 90 : (x1 + x2) / 2;
            return { edge, stroke, transfer, path: `M ${x1} ${y1} C ${bend} ${y1}, ${bend} ${y2}, ${x2} ${y2}` };
        }),
    };
};
