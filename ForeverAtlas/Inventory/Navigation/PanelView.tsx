// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import type { CharacterNames } from '../../Farming/useCharacterNames';
import { GuildBankChangesPanel } from '../GuildBank/Changes/GuildBankChangesPanel';
import { GuildBankReference } from '../GuildBank/Reference/GuildBankReference';
import type { InventoryOverview } from '../Holdings/Search/Search';
import type { ItemNames } from '../ItemCatalog/Listing/ItemLabel';
import { UnnamedItems } from '../ItemCatalog/UnnamedItems/UnnamedItems';
import { inventoryText } from '../inventoryText';
import { LiquidationPanel } from '../Valuation/Liquidation/LiquidationPanel';
import type { InventoryTab } from './inventorySections';

/** The views that read on their own, so they stay reachable before any holdings are observed. */
export type PanelTab = Extract<InventoryTab, 'sellDown' | 'unnamed' | 'guildBank'>;

export const isPanelTab = (tab: InventoryTab): tab is PanelTab => tab === 'sellDown' || tab === 'unnamed' || tab === 'guildBank';

export const PanelView = ({ tab, workspaceId, revision, characters, names, inventory }: {
    tab: PanelTab; workspaceId: Guid; revision: string; characters: CharacterNames; names: ItemNames; inventory?: Pick<InventoryOverview, 'isDemo'>;
}) => {
    const { view } = useTranslation(inventoryText);
    switch (tab) {
        case 'sellDown': return <LiquidationPanel workspaceId={workspaceId} revision={revision} />;
        case 'unnamed': return <>
            {inventory?.isDemo && <p className='inventory-secondary'>{view.unnamedDemo}</p>}
            <UnnamedItems inventory={inventory} workspaceId={workspaceId} revision={revision} characters={characters} />
        </>;
        case 'guildBank': return <div className='inventory-stack'>
            <GuildBankReference workspaceId={workspaceId} names={names} characters={characters} />
            <GuildBankChangesPanel workspaceId={workspaceId} names={names} characters={characters} />
        </div>;
    }
};
