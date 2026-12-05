// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { designText } from '../../Design/designText';
import { isItemIdLabel } from '../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ItemInfoInWorkspace } from '../../Inventory/ItemCatalog/Listing/Listing';

export interface GoalItems {
    names: ReadonlyMap<number, string>;
    loading: boolean;
    error?: string;
}

export const useGoalItems = (workspaceId: Guid): GoalItems => {
    const { query } = useTranslation(designText);
    const [result] = ItemInfoInWorkspace.use({ workspaceId });
    const workspace = workspaceId.toString();
    const rows = result.isAuthorized && result.isSuccess ? result.data : undefined;
    const names = useMemo(() => new Map<number, string>(rows
        ?.filter(row => row.workspaceId.toString() === workspace && !isItemIdLabel(row.observation.itemId, row.observation.name))
        .map(({ observation: { itemId, name } }) => [itemId, name])), [rows, workspace]);
    return {
        names,
        loading: result.isPerforming,
        error: !result.isAuthorized ? query.unauthorized : !result.isSuccess && !result.isPerforming ? query.failure : undefined,
    };
};
