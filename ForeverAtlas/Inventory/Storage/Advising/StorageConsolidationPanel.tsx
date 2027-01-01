// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { FoldedSection } from '../../../Design/FoldedSection';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { useTranslation } from '@cratis/arc.react';
import { AtlasLink } from '../../../Design/AtlasLink';
import { useInventoryLabels } from '../../useInventoryLabels';
import type { StorageConsolidation } from './Advising';
import { storageText } from './storageText';
import '../../inventory.css';

export const StorageConsolidationPanel = ({ items, workspaceId }: { items: readonly StorageConsolidation[]; workspaceId: string }) => {
    const { consolidation: text, item: itemLabel, unknown } = useTranslation(storageText);
    const { format, qty, locationLabel } = useInventoryLabels();
    const [choice, setChoice] = useState<boolean>();
    const searchFor = (tab: string) => `?${new URLSearchParams({ workspace: workspaceId, tab })}`;
    return (
        <FoldedSection title={`${text.title} · ${qty(items.length)}`} level='h2' choice={choice} onChoose={setChoice}>
            <p className='inventory-body inventory-secondary'>{text.note}</p>
            <p className='inventory-body inventory-secondary'>{text.surplusNote}</p>
            <div className='inventory-links'>
                <AtlasLink to={{ pathname: '/market', search: searchFor('sell') }}>{text.sell}</AtlasLink>
                <AtlasLink to={{ pathname: '/inventory', search: searchFor('routing') }}>{text.mail}</AtlasLink>
            </div>
            {items.length === 0 ? <p role='status' className='inventory-body inventory-secondary'>{text.empty}</p> : (
                <NativeCardTable layout='brief' observeRows aria-label={text.title}>
                    <thead>
                        <tr>
                            {[text.item, text.held, text.plan, text.restock, text.surplus, text.stackSize, text.partial].map(heading => <th key={heading} scope='col'>{heading}</th>)}
                        </tr>
                    </thead>
                    <tbody>
                        {items.map(item => (
                            <tr key={item.itemId}>
                                <th scope='row'>{item.itemName ?? format.fill(itemLabel, { id: item.itemId })}</th>
                                <td>{qty(item.held)}</td>
                                <td>{qty(item.planNeed)}</td>
                                <td>{qty(item.restockNeed)}</td>
                                <td>{qty(item.surplus)}</td>
                                <td>{item.stackSize == null ? unknown : qty(item.stackSize)}</td>
                                <td>{item.partialStacks.length === 0 ? text.noHint : item.partialStacks.map(stack => (
                                    <p key={`${stack.characterId}:${stack.location}`} className='inventory-body'>
                                        {format.fill(text.partialLine, { character: stack.characterName, location: locationLabel(stack.location), count: stack.count })}
                                    </p>
                                ))}</td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
            )}
        </FoldedSection>
    );
};
