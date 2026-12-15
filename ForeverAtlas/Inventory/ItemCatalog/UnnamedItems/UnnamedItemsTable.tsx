// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Column, DataTableCore } from '@cratis/components/DataTables';
import { Message } from '@cratis/components/Display';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { useInventoryLabels } from '../../useInventoryLabels';
import { formatWorklistIds, type buildWorklist } from './buildWorklist';
import { unnamedItemsText } from './unnamedItemsText';

type Worklist = ReturnType<typeof buildWorklist>;
type WorklistRow = Worklist[number];

export const UnnamedItemsTable = ({ rows, characters }: { rows: Worklist; characters: CharacterNames }) => {
    const text = useTranslation(unnamedItemsText);
    const { locationLabel, qty } = useInventoryLabels();
    const [copyMessage, setCopyMessage] = useState<{ ids: string; success: boolean }>();
    const ids = formatWorklistIds(rows);
    const copyIds = async () => {
        try {
            await navigator.clipboard.writeText(ids);
            setCopyMessage({ ids, success: true });
        } catch {
            setCopyMessage({ ids, success: false });
        }
    };
    const locationText = (location: string) => location === 'farmLoot' ? text.farmLoot
        : location === 'lootAward' ? text.lootAward : locationLabel(location);

    return <div className='inventory-stack'>
        <p className='inventory-body inventory-secondary'>{text.countNote}</p>
        <div className='inventory-row'>
            <Button size='small' onClick={copyIds}>{text.copy}</Button>
            {copyMessage?.ids === ids && <Message severity={copyMessage.success ? 'success' : 'error'}>
                {copyMessage.success ? text.copied : text.copyFailed}
            </Message>}
        </div>
        <DataTableCore data={rows} dataKey='itemId' emptyMessage={text.empty} mobileLayout='cards' scrollable scrollHeight='32rem'>
            <Column<WorklistRow> field='itemId' header={text.itemId} body={({ itemId }) => <div className='inventory-stack inventory-stack--tight'>
                <strong>{itemId}</strong><span>{text.unknown}</span><small>{text.hint}</small>
            </div>} />
            <Column<WorklistRow> header={text.location} body={({ locations }) => <ul>
                {locations.map(({ characterId, location, count }) => <li key={JSON.stringify([characterId, location])}>
                    {characters.nameOf(characterId)} · {locationText(location)} ({qty(count)})
                </li>)}
            </ul>} />
            <Column<WorklistRow> field='count' header={text.count} body={({ count }) => qty(count)} />
        </DataTableCore>
    </div>;
};
