// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { fillTemplate } from '../../Localization/fillTemplate';
import { AgendaSectionNav } from '../Navigation/AgendaSectionNav';
import { maxSpare, parseClock, parseMinutes, parseSteps, planBackwards } from './beReady';
import { beReadyText } from './beReadyText';
import { CountdownPlan } from './CountdownPlan';
import '../agenda.css';
import './BeReadyPage.css';

/** When to log in to be ready for a start time. Everything stays in the page. */
export const BeReadyPage = () => {
    const text = useTranslation(beReadyText);
    const id = useId();
    const [startText, setStart] = useState('20:00');
    const [spareText, setSpare] = useState('10');
    const [draft, setDraft] = useState('');

    const { steps, unread, tooMany } = parseSteps(draft);
    const start = parseClock(startText);
    const spare = parseMinutes(spareText, 0, maxSpare);

    const answer = () => {
        if (!draft.trim()) return <p className='agenda-text agenda-secondary'>{text.empty}</p>;
        if (start === undefined || spare === undefined || unread.length > 0 || tooMany) return <p className='agenda-text'>{text.fix}</p>;
        const plan = planBackwards(start, spare, steps);
        return plan ? <CountdownPlan plan={plan} /> : <p className='agenda-text'>{text.tooLong}</p>;
    };

    return (
        <section className='agenda-stack agenda-stack--loose be-ready'>
            <h1 className='agenda-title'>{text.title}</h1>
            <AgendaSectionNav active='beReady' />
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <div className='agenda-stack'>
                <div className='agenda-fields'>
                    <LabeledTextInput label={text.start} value={startText} onChange={setStart} width='160px' autoComplete='off'
                        error={start === undefined ? text.startInvalid : undefined} />
                    <LabeledTextInput label={text.spare} value={spareText} onChange={setSpare} width='160px' inputMode='numeric' autoComplete='off'
                        error={spare === undefined ? text.spareInvalid : undefined} />
                </div>
                <label htmlFor={id}>{text.steps}</label>
                <TextArea id={id} rows={6} value={draft} onChange={setDraft} aria-describedby={`${id}-help ${id}-notes`} />
                <small id={`${id}-help`} className='agenda-secondary'>{text.stepsHelp}</small>
                <div id={`${id}-notes`} role='status' className='agenda-stack agenda-stack--tight'>
                    {unread.length > 0 && <p className='agenda-text'>{fillTemplate(text.unread, { lines: unread.join(', ') })}</p>}
                    {tooMany && <p className='agenda-text'>{text.tooMany}</p>}
                </div>
                {!draft.trim() && <div><Button variant='outline' onClick={() => setDraft(text.exampleSteps)}>{text.example}</Button></div>}
            </div>
            <section className='agenda-stack' aria-live='polite'>
                <h2 className='agenda-heading'>{text.plan}</h2>
                {answer()}
            </section>
            <p className='agenda-text agenda-secondary'>{text.clock} {text.local}</p>
        </section>
    );
};
