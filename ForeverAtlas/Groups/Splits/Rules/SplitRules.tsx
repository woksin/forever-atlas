import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { integer, type SplitSectionProps } from '../splitScreenTypes';
import { splitText } from '../splitText';
import '../../../Agenda/agenda.css';
import { SetGroupSplitRule } from './Rules';
import { SplitWeighting } from './SplitWeighting';

export const SplitRules = ({ ids, details, run }: SplitSectionProps) => {
    const text = useTranslation(splitText);
    const [weighting, setWeighting] = useState(details.split.rule.weighting);
    const [cut, setCut] = useState(String(details.split.rule.bankerCutPercent));
    const [deduct, setDeduct] = useState(details.split.rule.deductAuctionCharges);
    const [estimate, setEstimate] = useState(details.split.rule.showUnsoldEstimate);
    const [setRule] = SetGroupSplitRule.use();
    return <Surface className='split-card'>
        <h2 className='agenda-heading'>{text.rules}</h2>
        <div className='split-fields'>
            <LabeledDropdown label={text.weighting} value={weighting} onChange={setWeighting} options={[
                { value: SplitWeighting.equal, label: text.equal }, { value: SplitWeighting.timePresent, label: text.timePresent }
            ]} />
            <LabeledTextInput label={text.cut} value={cut} onChange={setCut} inputMode='numeric' />
            <label><input type='checkbox' checked={deduct} onChange={event => setDeduct(event.currentTarget.checked)} /> {text.deduct}</label>
            <label><input type='checkbox' checked={estimate} onChange={event => setEstimate(event.currentTarget.checked)} /> {text.estimate}</label>
            <Button disabled={!integer(cut, 0, 20)} onClick={() => run(() => {
                Object.assign(setRule, { ...ids, rule: { weighting, bankerCutPercent: Number(cut), deductAuctionCharges: deduct, showUnsoldEstimate: estimate } });
                return setRule.execute();
            })}>{text.saveRule}</Button>
        </div>
    </Surface>;
};
