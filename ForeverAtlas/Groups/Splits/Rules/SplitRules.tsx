import { useState } from 'react';
import { Button, Surface } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { integer, type SplitSectionProps } from '../splitScreenTypes';
import { SetGroupSplitRule } from './Rules';
import { SplitWeighting } from './SplitWeighting';

export const SplitRules = ({ ids, details, run }: SplitSectionProps) => {
    const [weighting, setWeighting] = useState(details.split.rule.weighting);
    const [cut, setCut] = useState(String(details.split.rule.bankerCutPercent));
    const [deduct, setDeduct] = useState(details.split.rule.deductAuctionCharges);
    const [estimate, setEstimate] = useState(details.split.rule.showUnsoldEstimate);
    const [setRule] = SetGroupSplitRule.use();
    return <Surface className='split-card'>
        <h2>Split rules</h2>
        <div className='split-fields'>
            <LabeledDropdown label='Weighting' value={weighting} onChange={setWeighting} options={[
                { value: SplitWeighting.equal, label: 'Equal' }, { value: SplitWeighting.timePresent, label: 'Time present' }
            ]} />
            <LabeledTextInput label='Banker cut (0–20%)' value={cut} onChange={setCut} inputMode='numeric' />
            <label><input type='checkbox' checked={deduct} onChange={event => setDeduct(event.currentTarget.checked)} /> Deduct auction fees and lost deposits</label>
            <label><input type='checkbox' checked={estimate} onChange={event => setEstimate(event.currentTarget.checked)} /> Show unsold estimate (not paid)</label>
            <Button disabled={!integer(cut, 0, 20)} onClick={() => run(() => {
                Object.assign(setRule, { ...ids, rule: { weighting, bankerCutPercent: Number(cut), deductAuctionCharges: deduct, showUnsoldEstimate: estimate } });
                return setRule.execute();
            })}>Save rule</Button>
        </div>
    </Surface>;
};
