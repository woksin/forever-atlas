// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { useSearchParams } from 'react-router-dom';
import { AtlasLink } from '../../Design/AtlasLink';
import { SectionNav } from '../../Design/SectionNav';
import { inventoryText } from '../inventoryText';
import { type InventoryTab, inventorySections, sectionOf, tabSearch } from './inventorySections';
import '../inventory.css';

/** The section bar of the Inventory page, with the link to Storage under Move. */
export const InventorySectionNav = ({ tab, workspaceId }: { tab: InventoryTab; workspaceId: string }) => {
    const { page, sections } = useTranslation(inventoryText);
    const [params] = useSearchParams();
    const active = sectionOf(tab).key;
    return <>
        <SectionNav label={page.sectionsAria} active={active}
            sections={inventorySections.map(section => ({ key: section.key, label: sections[section.key], to: { search: `?${tabSearch(params, section.views[0])}` } }))} />
        {active === 'move' && <div className='inventory-row'>
            <AtlasLink to={`/inventory/storage?workspace=${workspaceId}`}>{page.storage}</AtlasLink>
        </div>}
    </>;
};
