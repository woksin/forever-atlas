import { useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { TradeWindowHintLabel } from '../../TradeWindows/TradeWindowHintLabel';
import { useTradeWindowHints } from '../../TradeWindows/useTradeWindowHints';
import type { SplitLootCandidate } from '../Linking/SplitCandidates';
import { integer, type SplitSectionProps } from '../splitScreenTypes';
import { AddGroupSplitPotItem, RemoveGroupSplitPotItem } from './Pot';

export const SplitPot = ({ details, ids, run, candidates }: SplitSectionProps & { candidates: SplitLootCandidate[] }) => {
    const [item, setItem] = useState('');
    const [quantity, setQuantity] = useState('1');
    const [estimate, setEstimate] = useState('');
    const [add] = AddGroupSplitPotItem.use();
    const [remove] = RemoveGroupSplitPotItem.use();
    const tradeWindowHint = useTradeWindowHints(ids.workspaceId, details.items.length > 0);
    return <Surface className='split-card'>
        <h2>Pot items</h2>
        <p>Choose only group loot. Suggestions may also include your personal loot.</p>
        {candidates.length > 0 && <ul className='split-list'>{candidates.map(row => <li key={row.itemId}>
            <Button variant='outline' onClick={() => { setItem(String(row.itemId)); setQuantity(String(row.suggestedQuantity)); setEstimate(''); }}>
                Review item #{row.itemId} × {row.suggestedQuantity}
            </Button>{' '}{[row.fromOwnLoot && 'Own loot', row.fromLootWindow && 'Loot window', row.fromFarmSession && 'Farm session'].filter(Boolean).join(', ')}
        </li>)}</ul>}
        <div className='split-fields'>
            <LabeledTextInput label='Item ID' value={item} onChange={setItem} inputMode='numeric' />
            <LabeledTextInput label='Quantity' value={quantity} onChange={setQuantity} inputMode='numeric' />
            <LabeledTextInput label='Estimate per item (copper, optional)' value={estimate} onChange={setEstimate} inputMode='numeric' />
            <Button disabled={!integer(item, 1, 2_147_483_647) || !integer(quantity, 1, 10_000) || (estimate !== '' && !integer(estimate, 0, 1_000_000_000))}
                onClick={async () => {
                    if (await run(() => {
                        Object.assign(add, { ...ids, item: { itemId: Number(item), quantity: Number(quantity), estimateUnitCopper: Number(estimate) } });
                        return add.execute();
                    })) { setItem(''); setQuantity('1'); setEstimate(''); }
                }}>Add to pot</Button>
        </div>
        <ul className='split-list'>{details.items.map(row => <li className='split-row' key={row.itemId}>
            <span>Item #{row.itemId}: {row.quantity - row.sold} unsold · {row.sold} sold ({row.vendorSold} vendor)
                <TradeWindowHintLabel hint={tradeWindowHint(row.itemId)} />
            </span>
            <Button variant='ghost' disabled={row.sold > 0} onClick={() => run(() => {
                Object.assign(remove, { ...ids, itemId: row.itemId });
                return remove.execute();
            })}>Remove item #{row.itemId}</Button>
        </li>)}</ul>
    </Surface>;
};
