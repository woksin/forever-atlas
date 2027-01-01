// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { fillTemplate } from '../../Localization/fillTemplate';
import { AgendaSectionNav } from '../Navigation/AgendaSectionNav';
import { useNow } from '../useNow';
import { formatRunClock, planOneMoreRun } from './oneMoreRun';
import { OneMoreRunAnswer } from './OneMoreRunAnswer';
import { oneMoreRunText } from './oneMoreRunText';
import '../agenda.css';
import './OneMoreRunPage.css';

export const OneMoreRunPage = () => {
    const text = useTranslation(oneMoreRunText);
    const id = useId();
    const now = useNow();
    const [runText, setRuns] = useState('');
    const [stopText, setStop] = useState('');
    const [breakText, setBreak] = useState('');
    const nowMinute = now.getHours() * 60 + now.getMinutes();
    const result = planOneMoreRun(runText, stopText, breakText, nowMinute);
    const issues = result.state === 'incomplete' ? result : undefined;
    const emptyRuns = !runText.trim();
    const runsError = () => {
        switch (issues?.runs?.kind) {
            case 'unreadable': return fillTemplate(text.runsUnreadable, { entry: issues.runs.entry });
            case 'tooMany': return text.runsTooMany;
            case 'missing': return emptyRuns ? undefined : text.runsMissing;
            default: return undefined;
        }
    };
    const runError = runsError();
    const stopError = issues?.stop === 'invalid' ? text.stopInvalid : issues?.stop === 'missing' && !emptyRuns ? text.stopMissing : undefined;
    const breakError = issues?.breakInvalid ? text.breakInvalid : undefined;
    const tryExample = () => {
        setRuns('42 min\n1:05\n1h 40m');
        setStop(formatRunClock(nowMinute + 90, 'en-GB'));
    };

    return (
        <section className='agenda-stack agenda-stack--loose one-more-run'>
            <h1 className='agenda-title'>{text.title}</h1>
            <AgendaSectionNav active='oneMoreRun' />
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <div className='agenda-stack'>
                <div className='agenda-stack agenda-stack--tight'>
                    <label htmlFor={id}>{text.runs}</label>
                    <TextArea id={id} rows={5} value={runText} onChange={setRuns} required invalid={!!runError}
                        aria-describedby={`${id}-help ${id}-error`} />
                    <small id={`${id}-help`} className='agenda-secondary'>{text.runsHelp}</small>
                    <div id={`${id}-error`} role='status' className='agenda-wrap one-more-run__error'>{runError}</div>
                </div>
                <div className='agenda-fields agenda-fields--wide'>
                    <LabeledTextInput label={text.stop} help={text.stopHelp} error={stopError} value={stopText} onChange={setStop}
                        width='260px' autoComplete='off' required />
                    <LabeledTextInput label={text.break} help={text.breakHelp} error={breakError} value={breakText} onChange={setBreak}
                        width='290px' inputMode='numeric' autoComplete='off' />
                </div>
                {emptyRuns && <div><Button variant='outline' onClick={tryExample}>{text.example}</Button></div>}
            </div>
            <div className='agenda-stack agenda-wrap' aria-live='polite'>
                {result.state === 'ready'
                    ? <OneMoreRunAnswer plan={result.plan} />
                    : <p className='agenda-text agenda-secondary'>{runError || stopError || breakError ? text.fix : text.empty}</p>}
            </div>
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
