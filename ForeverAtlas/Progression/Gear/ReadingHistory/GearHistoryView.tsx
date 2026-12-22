// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { useItemNames, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Panel } from '../../progressionShared';
import { gearChanges } from './gearChanges';
import { gearHistoryText } from './gearHistoryText';
import { GearHistoryForCharacter, type GearVersion } from './ReadingHistory';

function GearReading({ reading, previous, names }: { reading: GearVersion; previous?: GearVersion; names: ItemNames }) {
    const text = useTranslation(gearHistoryText);
    const { fill } = useMessageFormat();
    const slotName = (slot: number) => text.slots[slot] ?? fill(text.slot, { slot });
    const itemName = (id: number) => names.get(id)?.name ?? fill(text.itemId, { id });
    const changes = previous ? gearChanges(previous.slots, reading.slots) : [];

    return <>
        <p className='gear-text'>{reading.level != null ? fill(text.level, { level: reading.level }) : text.levelUnknown}</p>
        <h3 className='gear-heading'>{text.equipped}</h3>
        {reading.slots.length > 0 ? <ul className='gear-list'>
            {reading.slots.map(({ slot, itemId, itemLevel }) => <li key={slot}>
                {fill(text.slotItem, { slot: slotName(slot), item: itemName(itemId) })}
                {itemLevel != null && <div className='gear-muted'>{fill(text.itemLevel, { level: itemLevel })}</div>}
            </li>)}
        </ul> : <p className='gear-text'>{text.noItems}</p>}
        <h3 className='gear-heading'>{text.changes}</h3>
        {!previous ? <p className='gear-text'>{text.first}</p> : <ul className='gear-list'>
            {changes.map(change => <li key={change.slot}>
                {change.kind === 'swap' ? fill(text.swap, {
                    slot: slotName(change.slot), before: itemName(change.before), after: itemName(change.after),
                }) : fill(text[change.kind], { slot: slotName(change.slot), item: itemName(change.item) })}
            </li>)}
        </ul>}
    </>;
}

export function GearHistoryView({ characterId, workspaceId }: { characterId: Guid; workspaceId: Guid }) {
    const text = useTranslation(gearHistoryText);
    const { fill, instant } = useMessageFormat();
    const [result] = GearHistoryForCharacter.use({ workspaceId, characterId });
    const names = useItemNames(workspaceId);
    const [selectedTime, setSelectedTime] = useState<number>();
    const versions = result.data.find(row => row.workspaceId.toString() === workspaceId.toString() && row.id.toString() === characterId.toString())?.versions ?? [];
    const selected = versions.findIndex(version => version.observedAt.valueOf() === selectedTime);
    const index = selected < 0 ? versions.length - 1 : selected;
    const reading = versions[index];
    const timeAt = (at: number) => versions[at]?.observedAt.valueOf();

    return <Panel title={text.history}>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized}
            isSuccess={result.isSuccess} isEmpty={!reading} emptyMessage={text.empty}>
            {reading && <div className='gear-stack gear-stack--loose'>
                <p className='gear-text gear-muted'>{fill(text.startsAt, { date: instant(versions[0].observedAt) })}</p>
                {versions.length > 1 && <div className='gear-row'>
                    <Button disabled={index <= 0} onClick={() => setSelectedTime(timeAt(index - 1))}>{text.older}</Button>
                    <Button disabled={index >= versions.length - 1} onClick={() => setSelectedTime(timeAt(index + 1))}>{text.newer}</Button>
                </div>}
                <p className='gear-text' role='status'>{fill(text.reading, {
                    date: instant(reading.observedAt), position: versions.length - index, count: versions.length,
                })}</p>
                <GearReading reading={reading} previous={versions[index - 1]} names={names} />
            </div>}
        </QueryState>
    </Panel>;
}
