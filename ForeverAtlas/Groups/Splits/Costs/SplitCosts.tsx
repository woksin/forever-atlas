import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { SplitExpiredAuction } from '../Linking/SplitCandidates';
import { money, integer, type SplitSectionProps } from '../splitScreenTypes';
import { RecordGroupSplitCost, RemoveGroupSplitCost } from './Costs';
import { SplitCostKind } from './SplitCostKind';
import { splitText } from '../splitText';
import '../../../Agenda/agenda.css';

export const SplitCosts = ({ details, ids, run, expired }: SplitSectionProps & { expired: SplitExpiredAuction[] }) => {
    const text = useTranslation(splitText);
    const format = useMessageFormat();
    const amountText = (value: number) => money(value, format.locale);
    const costNames = {
        [SplitCostKind.repairs]: text.costNames.repairs, [SplitCostKind.consumables]: text.costNames.consumables,
        [SplitCostKind.lostDeposit]: text.costNames.lostDeposit, [SplitCostKind.other]: text.costNames.other
    };
    const removeNames = {
        [SplitCostKind.repairs]: text.removeCost.repairs, [SplitCostKind.consumables]: text.removeCost.consumables,
        [SplitCostKind.lostDeposit]: text.removeCost.lostDeposit, [SplitCostKind.other]: text.removeCost.other
    };
    const [kind, setKind] = useState(SplitCostKind.repairs);
    const [amount, setAmount] = useState('');
    const [costId, setCostId] = useState(() => Guid.create());
    const [record] = RecordGroupSplitCost.use();
    const [remove] = RemoveGroupSplitCost.use();
    return <Surface className='split-card'>
        <h2 className='agenda-heading'>{text.costs}</h2>
        {expired.length > 0 && <ul className='split-list'>{expired.map(row => <li className='split-row' key={String(row.auctionId)}>
            <span>{format.fill(text.expired, { item: row.itemId, time: new Date(row.observedAt).toLocaleString(),
                deposit: row.depositCopper ? amountText(row.depositCopper) : text.depositUnknown })}</span>
            <Button variant='outline' onClick={() => {
                setKind(SplitCostKind.lostDeposit); setCostId(row.auctionId); setAmount(row.depositCopper ? String(row.depositCopper) : '');
            }}>{text.reviewDeposit}</Button>
        </li>)}</ul>}
        <div className='split-fields'>
            <LabeledDropdown label={text.costType} value={kind} onChange={next => { setKind(next); setCostId(Guid.create()); }} options={
                Object.entries(costNames).map(([value, label]) => ({ value: Number(value) as SplitCostKind, label }))} />
            <LabeledTextInput label={text.costAmount} value={amount} onChange={setAmount} inputMode='numeric' />
            <Button disabled={!integer(amount, 1)} onClick={async () => {
                if (await run(() => {
                    Object.assign(record, { ...ids, cost: { id: costId, kind, copper: Number(amount) } });
                    return record.execute();
                })) { setAmount(''); setCostId(Guid.create()); }
            }}>{text.recordCost}</Button>
        </div>
        <ul className='split-list'>{details.split.costs.map(cost => <li className='split-row' key={String(cost.id)}>
            <span>{costNames[cost.kind]} · {amountText(cost.copper)}</span>
            <Button variant='ghost' onClick={() => run(() => {
                Object.assign(remove, { ...ids, costId: cost.id });
                return remove.execute();
            })}>{removeNames[cost.kind]}</Button>
        </li>)}</ul>
    </Surface>;
};
