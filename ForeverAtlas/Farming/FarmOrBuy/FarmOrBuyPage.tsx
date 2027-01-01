// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, Radio } from '@cratis/components/Common';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { FarmOrBuyAnswer } from './FarmOrBuyAnswer';
import type { FarmOrBuyDraft } from './FarmOrBuyDraft';
import { planFarmOrBuy } from './farmOrBuyInput';
import { farmOrBuyText } from './farmOrBuyText';
import '../../Agenda/agenda.css';
import './FarmOrBuyPage.css';

const initialDraft: FarmOrBuyDraft = { price: '', need: '1', useDropChance: false, rate: '', chance: '', minutes: '', income: '' };

export const FarmOrBuyPage = () => {
    const text = useTranslation(farmOrBuyText);
    const mode = useId();
    const [draft, setDraft] = useState(initialDraft);
    const result = planFarmOrBuy(draft);
    const chooseMode = (useDropChance: boolean) => setDraft(current => ({ ...current, useDropChance }));
    const tryExample = () => setDraft(current => ({ ...current, price: '2g 50s', need: '5', useDropChance: true, chance: '20', minutes: '6', income: '4g' }));
    const field = (name: keyof typeof text.fields) => ({
        label: text.fields[name].label,
        value: draft[name],
        onChange: (value: string) => setDraft(current => ({ ...current, [name]: value })),
        error: result.state === 'invalid' && result.fields.includes(name) ? text.fields[name].error : undefined,
        autoComplete: 'off',
    });

    return (
        <section className='agenda-stack agenda-stack--loose farm-or-buy'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <div className='agenda-stack'>
                <div className='farm-or-buy__columns'>
                    <LabeledTextInput {...field('price')} help={text.moneyHelp} required />
                    <LabeledTextInput {...field('need')} inputMode='numeric' required />
                </div>
                <fieldset className='agenda-fieldset'>
                    <legend>{text.how}</legend>
                    <Radio name={mode} value='rate' label={text.byRate} checked={!draft.useDropChance} onChange={() => chooseMode(false)} />
                    <Radio name={mode} value='chance' label={text.byChance} checked={draft.useDropChance} onChange={() => chooseMode(true)} />
                </fieldset>
                {draft.useDropChance ? (
                    <div className='farm-or-buy__columns'>
                        <LabeledTextInput {...field('chance')} inputMode='decimal' required />
                        <LabeledTextInput {...field('minutes')} inputMode='decimal' required />
                    </div>
                ) : <LabeledTextInput {...field('rate')} inputMode='decimal' width='240px' required />}
                <LabeledTextInput {...field('income')} help={text.moneyHelp} width='240px' />
                {!draft.price.trim() && <div><Button variant='outline' onClick={tryExample}>{text.example}</Button></div>}
            </div>
            <div className='agenda-stack agenda-wrap' aria-live='polite'>
                {result.state === 'ready'
                    ? <FarmOrBuyAnswer plan={result.plan} />
                    : <p className='agenda-text agenda-secondary'>{result.state === 'empty' ? text.empty : text.fix}</p>}
            </div>
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
