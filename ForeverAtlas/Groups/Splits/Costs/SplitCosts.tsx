import { useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import type { SplitExpiredAuction } from '../Linking/SplitCandidates';
import { copper, integer, type SplitSectionProps } from '../splitScreenTypes';
import { RecordGroupSplitCost, RemoveGroupSplitCost } from './Costs';
import { SplitCostKind } from './SplitCostKind';

const costNames = {
    [SplitCostKind.repairs]: 'Repairs', [SplitCostKind.consumables]: 'Consumables',
    [SplitCostKind.lostDeposit]: 'Lost auction deposit', [SplitCostKind.other]: 'Other agreed cost'
};

export const SplitCosts = ({ details, ids, run, expired }: SplitSectionProps & { expired: SplitExpiredAuction[] }) => {
    const [kind, setKind] = useState(SplitCostKind.repairs);
    const [amount, setAmount] = useState('');
    const [costId, setCostId] = useState(() => Guid.create());
    const [record] = RecordGroupSplitCost.use();
    const [remove] = RemoveGroupSplitCost.use();
    return <Surface className='split-card'>
        <h2>Costs</h2>
        {expired.length > 0 && <ul className='split-list'>{expired.map(row => <li className='split-row' key={String(row.auctionId)}>
            <span>Expired auction · item #{row.itemId} · {new Date(row.observedAt).toLocaleString()} · {row.depositCopper ? copper(row.depositCopper) : 'Deposit unknown'}</span>
            <Button variant='outline' onClick={() => {
                setKind(SplitCostKind.lostDeposit); setCostId(row.auctionId); setAmount(row.depositCopper ? String(row.depositCopper) : '');
            }}>Review lost deposit</Button>
        </li>)}</ul>}
        <div className='split-fields'>
            <LabeledDropdown label='Cost type' value={kind} onChange={next => { setKind(next); setCostId(Guid.create()); }} options={
                Object.entries(costNames).map(([value, label]) => ({ value: Number(value) as SplitCostKind, label }))} />
            <LabeledTextInput label='Cost in copper' value={amount} onChange={setAmount} inputMode='numeric' />
            <Button disabled={!integer(amount, 1)} onClick={async () => {
                if (await run(() => {
                    Object.assign(record, { ...ids, cost: { id: costId, kind, copper: Number(amount) } });
                    return record.execute();
                })) { setAmount(''); setCostId(Guid.create()); }
            }}>Record cost</Button>
        </div>
        <ul className='split-list'>{details.split.costs.map(cost => <li className='split-row' key={String(cost.id)}>
            <span>{costNames[cost.kind]} · {copper(cost.copper)}</span>
            <Button variant='ghost' onClick={() => run(() => {
                Object.assign(remove, { ...ids, costId: cost.id });
                return remove.execute();
            })}>Remove {costNames[cost.kind].toLowerCase()}</Button>
        </li>)}</ul>
    </Surface>;
};
