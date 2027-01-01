import { useId, useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { useRevealLinkedRow } from '../../../Design/useRevealLinkedRow';
import { formatRelative } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { itemName, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { ReplacementAsksForCharacter } from './Asks/Asks';
import type { ConsumableNeedRow } from './needContract';
import { substitutionsText } from './substitutionsText';
import '../../inventory.css';

export type ReplacementChoices = Readonly<Record<string, number>>;
export type Replacement = { itemId: number; quantity: number };

export const needKey = (need: ConsumableNeedRow): string =>
    JSON.stringify([need.group.id.toString(), need.group.itemIds, need.target, need.shortfall]);

export const confirmedReplacement = (need: ConsumableNeedRow, choices: ReplacementChoices): Replacement | undefined => {
    const itemId = choices[needKey(need)];
    const quantity = need.shortfall;
    return itemId && quantity && quantity > 0 && need.group.itemIds.includes(itemId) ? { itemId, quantity } : undefined;
};

const NeedChoice = ({ items, nameOf, suggested, confirmed, quantity, onChange }: {
    items: readonly number[]; nameOf: (id: number) => string; suggested?: number;
    confirmed?: number; quantity: number; onChange: (item?: number) => void;
}) => {
    const text = useTranslation(substitutionsText);
    const format = useMessageFormat();
    const selectId = useId();
    const [draft, setDraft] = useState<number>();
    const selected = draft && items.includes(draft) ? draft : suggested && items.includes(suggested) ? suggested : items[0];
    if (confirmed && items.includes(confirmed)) return <div className='inventory-row'>
        <p role='status'>{format.fill(text.confirmed, { item: nameOf(confirmed), count: quantity })}</p>
        <Button size='small' variant='ghost' onClick={() => onChange()}>{text.clear}</Button>
    </div>;
    if (items.length === 0) return <p className='inventory-body'>{text.noVendor}</p>;
    return <div className='inventory-row'>
        <div className='inventory-field inventory-field--select'>
            <label className='inventory-field__label' id={`${selectId}-label`} htmlFor={selectId}>{text.choose}</label>
            <Dropdown<number | null> id={selectId} aria-labelledby={`${selectId}-label`} placeholder=''
                value={selected ?? null} onChange={value => { if (value != null) setDraft(value); }}
                options={items.map(item => ({ value: item, label: nameOf(item) }))} />
        </div>
        <Button size='small' variant='outline' onClick={() => onChange(selected)}>{text.confirm}</Button>
    </div>;
};

export const SubstitutionNeeds = ({ workspaceId, characterId, needs, names, choices, onChoice, routable, linkedItemId }: {
    workspaceId: Guid; characterId: Guid; needs: readonly ConsumableNeedRow[]; names?: ItemNames;
    choices: ReplacementChoices; onChoice: (key: string, item?: number) => void;
    routable?: ReadonlyMap<string, readonly number[]>;
    linkedItemId?: number;
}) => {
    const text = useTranslation(substitutionsText);
    const format = useMessageFormat();
    const reveal = useRevealLinkedRow();
    const [result] = ReplacementAsksForCharacter.when(needs.length > 0).use(needs.length > 0 ? { workspaceId, characterId } : undefined);
    const asks = result.isSuccess && result.isAuthorized ? result.data ?? [] : [];
    if (needs.length === 0) return null;
    const now = new Date();
    const nameOf = (id: number) => itemName(id, names, `#${id}`);
    return <div className='inventory-stack inventory-stack--tight'>
        <p className='inventory-body inventory-secondary'>{text.planningOnly}</p>
        {needs.map(need => {
            const key = needKey(need);
            // The query orders fresh, real asks by exact copper then newest evidence.
            const ask = asks.find(ask => need.group.itemIds.includes(ask.itemId));
            const stock = need.members.map(member => format.fill(text.stockMember,
                { item: nameOf(member.itemId), count: member.observedQuantity ?? text.unknown })).join(' · ');
            const linked = linkedItemId !== undefined && need.group.itemIds.includes(linkedItemId);
            return <Surface key={key} ref={linked ? reveal : undefined} tabIndex={linked ? -1 : undefined} as='article' className='inventory-surface'>
                <div className='inventory-stack inventory-stack--tight'>
                    <h6 className='inventory-subtitle'>{need.group.name}</h6>
                    <p>{format.fill(text.stock, { target: need.target, stock: need.observedQuantity ?? text.unknown, shortfall: need.shortfall ?? text.unknown })}</p>
                    <p className='inventory-body'>{stock}</p>
                    {need.freshUsableQuantity != null && <p className='inventory-body'>{format.fill(text.freshUsable, { count: need.freshUsableQuantity })}</p>}
                    {need.stockObservedAt && <p className='inventory-body inventory-secondary'>{format.fill(text.stockAge, { when: formatRelative(need.stockObservedAt, now, format.locale) })}{need.stockIsStale && ` · ${text.staleStock}`}</p>}
                    <p className='inventory-body'>{ask ? format.fill(text.ask, { item: nameOf(ask.itemId), copper: ask.copper,
                        source: ask.source, market: ask.market, when: formatRelative(ask.observedAt, now, format.locale) }) : text.askUnknown}</p>
                    {need.shortfall != null && need.shortfall > 0 && <NeedChoice items={routable ? routable.get(key) ?? [] : need.group.itemIds}
                        nameOf={nameOf} quantity={need.shortfall} suggested={ask?.itemId} confirmed={choices[key]} onChange={item => onChoice(key, item)} />}
                </div>
            </Surface>;
        })}
    </div>;
};
