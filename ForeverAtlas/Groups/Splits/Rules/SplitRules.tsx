import { useTranslation } from '@cratis/arc.react';
import { Button, Surface } from '@cratis/components/Common';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { integer, type SplitSectionProps } from '../splitScreenTypes';
import { splitText } from '../splitText';
import { useSplitDraft } from '../useSplitDraft';
import '../../../Agenda/agenda.css';
import { SetGroupSplitRule } from './Rules';
import { SplitWeighting } from './SplitWeighting';

type RuleFields = { weighting: SplitWeighting; cut: string; deduct: boolean; estimate: boolean };

const sameRule = (left: RuleFields, right: RuleFields) =>
    left.weighting === right.weighting && left.cut === right.cut && left.deduct === right.deduct && left.estimate === right.estimate;

export const SplitRules = ({ ids, details, run }: SplitSectionProps) => {
    const text = useTranslation(splitText);
    const stored = details.split.rule;
    const { value, edit, saved } = useSplitDraft({ weighting: stored.weighting, cut: String(stored.bankerCutPercent),
        deduct: stored.deductAuctionCharges, estimate: stored.showUnsoldEstimate }, sameRule);
    const { weighting, cut, deduct, estimate } = value;
    const [setRule] = SetGroupSplitRule.use();
    return <Surface className='split-card'>
        <h2 className='agenda-heading'>{text.rules}</h2>
        <div className='split-fields'>
            <LabeledDropdown label={text.weighting} value={weighting} onChange={next => edit({ ...value, weighting: next })} options={[
                { value: SplitWeighting.equal, label: text.equal }, { value: SplitWeighting.timePresent, label: text.timePresent }
            ]} />
            <LabeledTextInput label={text.cut} value={cut} onChange={next => edit({ ...value, cut: next })} inputMode='numeric' />
            <label><input type='checkbox' checked={deduct} onChange={event => edit({ ...value, deduct: event.currentTarget.checked })} /> {text.deduct}</label>
            <label><input type='checkbox' checked={estimate} onChange={event => edit({ ...value, estimate: event.currentTarget.checked })} /> {text.estimate}</label>
            <Button disabled={!integer(cut, 0, 20)} onClick={() => run(async () => {
                const bankerCutPercent = Number(cut);
                Object.assign(setRule, { ...ids, rule: { weighting, bankerCutPercent, deductAuctionCharges: deduct, showUnsoldEstimate: estimate } });
                const outcome = await setRule.execute();
                if (outcome.isSuccess) saved({ ...value, cut: String(bankerCutPercent) });
                return outcome;
            })}>{text.saveRule}</Button>
        </div>
    </Surface>;
};
