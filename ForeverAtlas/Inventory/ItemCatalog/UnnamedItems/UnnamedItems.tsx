// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { LootAddonItemsInWorkspace } from '../../../Accounts/Import/LootAddons/Reading';
import { QueryState, type QueryStateProps } from '../../../Design/QueryState';
import { SessionsInWorkspace } from '../../../Farming/Sessions/Journal';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import type { InventoryOverview } from '../../Holdings/Search';
import { ItemInfoInWorkspace } from '../Listing';
import { buildWorklist } from './buildWorklist';
import { UnnamedItemsTable } from './UnnamedItemsTable';
import { unnamedItemsText } from './unnamedItemsText';
import { useHoldingEvidence } from './useHoldingEvidence';

interface UnnamedItemsProps {
    workspaceId: Guid;
    revision: string;
    characters: CharacterNames;
}

type QueryStatus = Pick<QueryStateProps, 'isReady' | 'isPerforming' | 'isAuthorized' | 'isSuccess'>;

const combineStatus = (sources: readonly QueryStatus[]): QueryStatus => ({
    isReady: sources.every(source => source.isReady),
    isPerforming: sources.some(source => source.isPerforming),
    isAuthorized: sources.every(source => source.isAuthorized),
    isSuccess: sources.every(source => source.isSuccess),
});

const useWorklist = (workspaceId: Guid, revision: string) => {
    const [catalog] = ItemInfoInWorkspace.use({ workspaceId });
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const [awards] = LootAddonItemsInWorkspace.use({ workspaceId });
    const holdings = useHoldingEvidence(workspaceId, revision);
    const rows = useMemo(() => buildWorklist([
        ...(holdings?.status === 'success' ? holdings.rows : []),
        ...sessions.data.filter(session => !session.isSample).flatMap(session => session.loot.map(loot => ({
            itemId: loot.itemId, characterId: session.characterId?.toString(), location: 'farmLoot', count: loot.quantity,
        }))),
        ...awards.data.flatMap(award => award.itemIds.map(itemId => ({
            itemId, characterId: award.characterId.toString(), location: 'lootAward', count: 1,
        }))),
    ], catalog.data), [holdings, sessions.data, awards.data, catalog.data]);
    const holdingsStatus = {
        isReady: !!holdings, isPerforming: !holdings,
        isAuthorized: holdings?.status !== 'unauthorized', isSuccess: holdings?.status !== 'failed',
    };
    return { rows, status: combineStatus([holdingsStatus, catalog, sessions, awards]) };
};

const UnnamedItemsView = ({ workspaceId, revision, characters }: UnnamedItemsProps) => {
    const text = useTranslation(unnamedItemsText);
    const { rows, status } = useWorklist(workspaceId, revision);
    return <QueryState {...status} hasData={false} isEmpty={rows.length === 0} emptyMessage={text.empty}>
        <UnnamedItemsTable rows={rows} characters={characters} />
    </QueryState>;
};

export const UnnamedItems = ({ inventory, ...props }: UnnamedItemsProps & { inventory?: Pick<InventoryOverview, 'isDemo'> }) => {
    const text = useTranslation(unnamedItemsText);
    const [expanded, setExpanded] = useState(false);
    if (inventory?.isDemo !== false) return null;
    return <details className='inventory-disclosure' open={expanded} onToggle={event => setExpanded(event.currentTarget.open)}>
        <summary className='inventory-disclosure__summary'><span className='inventory-heading'>{text.title}</span></summary>
        {expanded && <div className='inventory-disclosure__body'><UnnamedItemsView {...props} /></div>}
    </details>;
};
