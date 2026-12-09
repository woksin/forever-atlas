// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

export const companionPath = '/companion';

export const companionItemPath = (itemId: number, workspaceId: string, marketKey?: string) => {
    const params = new URLSearchParams({ workspace: workspaceId });
    if (marketKey) params.set('market', marketKey);
    return `/market/items/${itemId}?${params}`;
};
