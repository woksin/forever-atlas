// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { Guid } from '@cratis/fundamentals';
import { ItemInfoInWorkspace } from './Listing';
import './ItemLabel.css';

type ObservedName = { name: string; quality?: number | null };
export type ItemNames = ReadonlyMap<number, ObservedName>;

export const useItemNames = (workspaceId?: Guid): ItemNames => {
    const [result] = ItemInfoInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    return useMemo(() => new Map<number, ObservedName>(result.data
        .filter(entry => entry.workspaceId.toString() === workspaceId?.toString())
        .map(({ observation }) => [observation.itemId, observation])), [result.data, workspaceId]);
};

// Quality colours live in ItemLabel.css, adjusted for contrast on the app's light and dark surfaces.
const coloredQualities: ReadonlySet<number> = new Set([0, 2, 3, 4, 5, 6, 7]);

export const isItemIdLabel = (itemId: number, name: string | undefined) =>
    !name || [`item #${itemId}`, `item ${itemId}`].includes(name.toLowerCase());

export const itemName = (itemId: number, names?: ItemNames, fallback?: string) =>
    names?.get(itemId)?.name ?? (fallback && !isItemIdLabel(itemId, fallback) ? fallback : `Item #${itemId}`);

export const ItemLabel = ({ itemId, names, fallback }: { itemId: number; names?: ItemNames; fallback?: string }) => {
    const quality = names?.get(itemId)?.quality;
    const name = itemName(itemId, names, fallback);
    return quality != null && coloredQualities.has(quality)
        ? <span className='item-label' data-quality={quality}>{name}</span>
        : <>{name}</>;
};
