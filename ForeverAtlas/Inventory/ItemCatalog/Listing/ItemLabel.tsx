// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { Box } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ItemInfoInWorkspace } from './Listing';

type ObservedName = { name: string; quality?: number | null };
export type ItemNames = ReadonlyMap<number, ObservedName>;

export const useItemNames = (workspaceId?: Guid): ItemNames => {
    const [result] = ItemInfoInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    return useMemo(() => new Map<number, ObservedName>(result.data
        .filter(entry => entry.workspaceId.toString() === workspaceId?.toString())
        .map(({ observation }) => [observation.itemId, observation])), [result.data, workspaceId]);
};

// Quality colours are adjusted for contrast on the app's light and dark surfaces.
const qualityColors: Readonly<Record<number, readonly [string, string]>> = {
    0: ['#535E6D', '#AAB5C4'],
    2: ['#1B6B24', '#5CD261'],
    3: ['#235AB4', '#78A9FF'],
    4: ['#7431A4', '#C597FF'],
    5: ['#914400', '#FFAA59'],
    6: ['#735416', '#F0CE84'],
    7: ['#20666C', '#8DDBE0'],
};

export const isItemIdLabel = (itemId: number, name: string | undefined) =>
    !name || [`item #${itemId}`, `item ${itemId}`].includes(name.toLowerCase());

export const itemName = (itemId: number, names?: ItemNames, fallback?: string) =>
    names?.get(itemId)?.name ?? (fallback && !isItemIdLabel(itemId, fallback) ? fallback : `Item #${itemId}`);

export const ItemLabel = ({ itemId, names, fallback }: { itemId: number; names?: ItemNames; fallback?: string }) => {
    const quality = names?.get(itemId)?.quality;
    const colors = quality == null ? undefined : qualityColors[quality];
    const name = itemName(itemId, names, fallback);
    return colors
        ? <Box component='span' sx={{ color: theme => colors[theme.palette.mode === 'dark' ? 1 : 0] }}>{name}</Box>
        : <>{name}</>;
};
