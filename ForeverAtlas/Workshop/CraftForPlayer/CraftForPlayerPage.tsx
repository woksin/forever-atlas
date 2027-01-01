// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { TextArea } from '@cratis/components/Common';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { fillTemplate } from '../../Localization/fillTemplate';
import { CraftForPlayerAnswer } from './CraftForPlayerAnswer';
import type { CraftForPlayerDraft } from './CraftForPlayerDraft';
import { craftForPlayerText } from './craftForPlayerText';
import { maxCraftItemLength, quoteFromDraft, readCraftMinutes } from './craftQuoteInput';
import '../../Agenda/agenda.css';
import './CraftForPlayerPage.css';

const initialDraft: CraftForPlayerDraft = { item: '', materials: '', minutes: '', hourly: '', extra: '', offer: '' };

export const CraftForPlayerPage = () => {
    const text = useTranslation(craftForPlayerText);
    const id = useId();
    const [draft, setDraft] = useState(initialDraft);
    const result = quoteFromDraft(draft);
    const unreadLines = result.state === 'invalid' ? result.unreadLines : [];
    const invalidMaterials = unreadLines.length > 0;
    const hourlyRequired = (readCraftMinutes(draft.minutes) ?? 0) > 0;
    const bind = (name: keyof CraftForPlayerDraft) => ({
        value: draft[name],
        onChange: (value: string) => setDraft(current => ({ ...current, [name]: value })),
        autoComplete: 'off',
    });
    const field = (name: keyof typeof text.fields) => ({
        ...bind(name),
        label: text.fields[name].label,
        error: result.state === 'invalid' && result.fields.includes(name) ? text.fields[name].error : undefined,
    });

    return (
        <section className='agenda-stack agenda-wrap craft-for-player'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <LabeledTextInput {...bind('item')} label={text.item} maxLength={maxCraftItemLength} />
            <div className='agenda-stack agenda-stack--tight'>
                <label htmlFor={id}>{text.materials}</label>
                <TextArea {...bind('materials')} id={id} rows={2} invalid={invalidMaterials}
                    aria-describedby={invalidMaterials ? `${id}-help ${id}-error` : `${id}-help`} />
                <small id={`${id}-help`} className='agenda-secondary'>{text.materialsHelp}</small>
                {invalidMaterials && <small id={`${id}-error`} className='labeled-field__error' role='status'>
                    {fillTemplate(text.unread, { lines: unreadLines.join(', ') })}
                </small>}
            </div>
            <div className='craft-for-player__fields'>
                <LabeledTextInput {...field('minutes')} inputMode='decimal' help={text.timeHelp} />
                <LabeledTextInput {...field('hourly')} help={text.moneyHelp} required={hourlyRequired} />
                <LabeledTextInput {...field('extra')} />
                <LabeledTextInput {...field('offer')} />
            </div>
            <div className='agenda-stack' aria-live='polite'>
                {result.state === 'ready'
                    ? <CraftForPlayerAnswer quote={result.quote} item={draft.item.trim()} />
                    : <p className='agenda-text agenda-secondary'>{result.state === 'invalid' ? text.fix : text[result.state]}</p>}
            </div>
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
