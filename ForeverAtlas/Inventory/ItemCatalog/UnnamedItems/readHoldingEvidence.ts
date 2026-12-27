// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { QueryResult } from '@cratis/arc/queries';
import type { ArcClientFactory } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { InventoryForWorkspace, type InventoryOverview } from '../../Holdings/Search';
import type { ItemEvidence } from './ItemEvidence';

const pageSize = 200;

const requireHoldingsPage = (result: QueryResult<InventoryOverview>) => {
    const page = result.data;
    const ready = result.isReady && result.isSuccess;
    if (!ready || !page) throw new Error('Holdings unavailable');
    if (page.isDemo) throw new Error('Sample holdings are not item evidence');
    return page;
};

const expectCompletePage = (page: InventoryOverview, offset: number, total: number) => {
    const rangeMatches = page.offset === offset && page.totalRowCount === total;
    if (!rangeMatches || page.rows.length !== Math.min(pageSize, total - offset)) {
        throw new Error('Holdings changed while reading pages');
    }
};

export const readHoldingEvidence = async (clients: ArcClientFactory, workspaceId: Guid, signal: AbortSignal) => {
    const query = clients.create(InventoryForWorkspace);
    const rows: ItemEvidence[] = [];
    let total: number | undefined;
    do {
        signal.throwIfAborted();
        const offset = rows.length;
        const result = await query.perform({ workspaceId, orderBy: 'itemId', limit: pageSize, offset });
        if (!result.isAuthorized) return undefined;
        const page = requireHoldingsPage(result);
        total ??= page.totalRowCount;
        expectCompletePage(page, offset, total);
        for (const row of page.rows) {
            rows.push({ itemId: row.itemId, characterId: row.characterId.toString(), location: row.location, count: row.quantity });
        }
    } while (rows.length < total);
    return rows;
};
