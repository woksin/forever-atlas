import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { TradeWindowHintLabel } from '../../TradeWindows/TradeWindowHintLabel';
import { useTradeWindowHints } from '../../TradeWindows/useTradeWindowHints';
import type { SplitLootCandidate } from '../Linking/SplitCandidates';
import { integer, type SplitSectionProps } from '../splitScreenTypes';
import { AddGroupSplitPotItem, RemoveGroupSplitPotItem } from './Pot';
import { splitText } from '../splitText';
import '../../../Agenda/agenda.css';

export const SplitPot = ({ details, ids, run, candidates }: SplitSectionProps & { candidates: SplitLootCandidate[] }) => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const [item, setItem] = useState('');
    const [quantity, setQuantity] = useState('1');
    const [estimate, setEstimate] = useState('');
    const [add] = AddGroupSplitPotItem.use();
    const [remove] = RemoveGroupSplitPotItem.use();
    const tradeWindowHint = useTradeWindowHints(ids.workspaceId, details.items.length > 0);
    return <Surface className='split-card'>
        <h2 className='agenda-heading'>{text.pot}</h2>
        <p>{text.potHint}</p>
        {candidates.length > 0 && <ul className='split-list'>{candidates.map(row => <li key={row.itemId}>
            <Button variant='outline' onClick={() => { setItem(String(row.itemId)); setQuantity(String(row.suggestedQuantity)); setEstimate(''); }}>
                {format.fill(text.review, { item: row.itemId, quantity: row.suggestedQuantity })}
            </Button>{' '}{[row.fromOwnLoot && text.ownLoot, row.fromLootWindow && text.lootWindow, row.fromFarmSession && text.farmSession].filter(Boolean).join(', ')}
        </li>)}</ul>}
        <div className='split-fields'>
            <LabeledTextInput label={text.itemId} value={item} onChange={setItem} inputMode='numeric' />
            <LabeledTextInput label={text.quantity} value={quantity} onChange={setQuantity} inputMode='numeric' />
            <LabeledTextInput label={text.unitEstimate} value={estimate} onChange={setEstimate} inputMode='numeric' />
            <Button disabled={!integer(item, 1, 2_147_483_647) || !integer(quantity, 1, 10_000) || (estimate !== '' && !integer(estimate, 0, 1_000_000_000))}
                onClick={async () => {
                    if (await run(() => {
                        Object.assign(add, { ...ids, item: { itemId: Number(item), quantity: Number(quantity), estimateUnitCopper: Number(estimate) } });
                        return add.execute();
                    })) { setItem(''); setQuantity('1'); setEstimate(''); }
                }}>{text.add}</Button>
        </div>
        <ul className='split-list'>{details.items.map(row => <li className='split-row' key={row.itemId}>
            <span>{format.fill(text.potItem, { item: row.itemId, unsold: row.quantity - row.sold, sold: row.sold, vendor: row.vendorSold })}
                <TradeWindowHintLabel hint={tradeWindowHint(row.itemId)} />
            </span>
            <Button variant='ghost' disabled={row.sold > 0} onClick={() => run(() => {
                Object.assign(remove, { ...ids, itemId: row.itemId });
                return remove.execute();
            })}>{format.fill(text.removeItem, { item: row.itemId })}</Button>
        </li>)}</ul>
    </Surface>;
};
