// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatCopper } from '../../../Design/format';
import { talentPlansText } from './talentPlansText';
import './talents.css';

const fields = [
    { key: 'previousResets', initial: '0', step: '1' },
    { key: 'firstGold', initial: '1', step: '0.0001' },
    { key: 'secondGold', initial: '5', step: '0.0001' },
    { key: 'increaseGold', initial: '5', step: '0.0001' },
    { key: 'capGold', initial: '50', step: '0.0001' },
] as const;

const estimate = (values: string[]) => {
    if (!values.every((value, index) => (index === 0 ? /^\d{1,6}$/ : /^\d{1,6}(\.\d{1,4})?$/).test(value))) return undefined;
    const [count, first, second, increase, cap] = values.map((value, index) => Math.round(Number(value) * (index === 0 ? 1 : 10000)));
    if (first > second || second > cap) return undefined;
    return count === 0 ? first : Math.min(cap, second + (count - 1) * increase);
};

export const RespecEstimate = ({ needsReset }: { needsReset?: boolean }) => {
    const text = useTranslation(talentPlansText);
    const format = useMessageFormat();
    const ids = useId();
    const [values, setValues] = useState<string[]>(() => fields.map(field => field.initial));
    const cost = estimate(values);
    return <div className='talents__grid'>
        <span className='talents__subtitle'>{text.respecTitle}</span>
        <p className='talents__text'>{text.respecDescription}</p>
        <p className='talents__text'>{needsReset === undefined ? text.resetUnknown : needsReset ? text.resetNeeded : text.resetNotNeeded}</p>
        <div className='talents__fields talents__fields--narrow'>
            {fields.map(({ key, step }, index) => <div key={key} className='talents__field'>
                <label htmlFor={`${ids}-${key}`}>{text[key]}</label>
                <input id={`${ids}-${key}`} className='talents__number' type='number' min={0} step={step} value={values[index]}
                    onChange={event => setValues(values.map((value, at) => at === index ? event.target.value : value))} />
            </div>)}
        </div>
        <p className='talents__text' aria-live='polite'>
            {cost === undefined ? text.invalidSchedule : format.fill(text.resetEstimate, { cost: formatCopper(cost, format.locale) })}
        </p>
    </div>;
};
