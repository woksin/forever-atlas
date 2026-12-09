import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { ShoppingListPreviewItem } from './Previewing';
import { shoppingListsText } from './shoppingListsText';
import '../ShoppingLists.css';

export type Destination = 'skip' | 'wanted' | 'watch' | 'restock';
export type Choice = Record<Exclude<Destination, 'skip'>, boolean>;

interface ShoppingListRowProps {
    item: ShoppingListPreviewItem;
    destinations: Record<Destination, string>;
    listDefault: Destination;
    choices: Choice;
    existingRestock: boolean;
    disabled: boolean;
    confirmed: boolean;
    failed: boolean;
    onConfirm: (destination: Destination, quantity: number) => void;
}

export const ShoppingListRow = ({ item, destinations, listDefault, choices, existingRestock, disabled, confirmed, failed, onConfirm }: ShoppingListRowProps) => {
    const text = useTranslation(shoppingListsText);
    const format = useMessageFormat();
    const [destination, setDestination] = useState<Destination | ''>('');
    const [quantity, setQuantity] = useState(item.quantity == null ? '' : String(item.quantity));
    const target = destination || listDefault;
    const count = Number(quantity);
    const validQuantity = /^[0-9]{1,7}$/.test(quantity) && count > 0 && count <= 1_000_000;
    const canConfirm = !disabled && !confirmed && item.itemId != null && target !== 'skip' && choices[target] &&
        (target !== 'restock' || (!existingRestock && validQuantity));

    return <Surface as='div' className='shopping-lists__item'>
        <p className='shopping-lists__text shopping-lists__wrap'>
            {item.itemId == null ? text.unresolved : item.itemName || format.fill(text.itemId, { id: item.itemId })}
            {item.quantity != null && ` · ${format.fill(text.sourceQuantity, { quantity: item.quantity })}`}
        </p>
        <p className='shopping-lists__secondary shopping-lists__wrap'>{item.source}</p>
        {item.itemId != null && !item.observed && <p className='shopping-lists__secondary'>{text.notObserved}</p>}
        {confirmed ? <p className='shopping-lists__text'><Tag severity='success' value={text.confirmed} /></p> : item.itemId != null && <>
            <div className='shopping-lists__controls'>
                <LabeledDropdown label={text.itemTarget} value={destination || 'default'} disabled={disabled}
                    onChange={value => setDestination(value === 'default' ? '' : value as Destination)}
                    options={[{ value: 'default', label: `${text.useDefault} · ${destinations[listDefault]}` },
                        ...Object.entries(destinations).map(([value, label]) => ({ value, label }))]} />
                {target === 'restock' && <LabeledTextInput label={text.targetQuantity} value={quantity} disabled={disabled}
                    onChange={setQuantity} inputMode='numeric' maxLength={7} />}
                <Button variant='outline' disabled={!canConfirm} onClick={() => onConfirm(target, count)}>{text.confirm}</Button>
            </div>
            {target === 'restock' && existingRestock && <div role='alert'><Message severity='info' text={text.existingRestock} live={false} /></div>}
            {failed && <Message severity='error' text={text.saveFailed} />}
        </>}
    </Surface>;
};
