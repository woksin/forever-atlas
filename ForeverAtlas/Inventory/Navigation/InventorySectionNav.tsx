// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Link, useSearchParams } from 'react-router-dom';
import { AtlasLink } from '../../Design/AtlasLink';
import { inventoryText } from '../inventoryText';
import { type InventoryTab, inventorySections, sectionOf, tabSearch } from './inventorySections';
import '../inventory.css';

/** The section bar of the Inventory page, with the link to Storage under Move. */
export const InventorySectionNav = ({ tab, workspaceId }: { tab: InventoryTab; workspaceId: string }) => {
    const { page, sections } = useTranslation(inventoryText);
    const [params] = useSearchParams();
    const active = sectionOf(tab).key;
    return <>
        <nav aria-label={page.sectionsAria}>
            <ul className='inventory-sections'>
                {inventorySections.map(section => (
                    <li key={section.key}>
                        <Link to={{ search: `?${tabSearch(params, section.views[0])}` }} className='inventory-sections__link'
                            aria-current={section.key === active ? 'page' : undefined}>{sections[section.key]}</Link>
                    </li>
                ))}
            </ul>
        </nav>
        {active === 'move' && <div className='inventory-row'>
            <AtlasLink to={`/inventory/storage?workspace=${workspaceId}`}>{page.storage}</AtlasLink>
        </div>}
    </>;
};
