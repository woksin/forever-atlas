// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea, TextInput } from '@cratis/components/Common';
import { fillTemplate } from '../../Localization/fillTemplate';
import { maxNameCharacters } from '../RaidJobs/raidJobInput';
import { maxCount, maxNameBytes, maxPlaces, maxPlayers } from './fairBenchInput';
import { planFairBench } from './fairBench';
import { FairBenchPlanView } from './FairBenchPlanView';
import { fairBenchText } from './fairBenchText';
import '../../Agenda/agenda.css';
import './FairBenchPage.css';

/** The draft and all of its results stay in the page. */
export const FairBenchPage = () => {
    const text = useTranslation(fairBenchText);
    const id = useId();
    const input = useRef<HTMLTextAreaElement>(null);
    const [draft, setDraft] = useState('');
    const [places, setPlaces] = useState('25');
    const [tank, setTank] = useState('0');
    const [healer, setHealer] = useState('0');
    const result = planFairBench(draft, places, tank, healer);
    const issues = result.state === 'invalid' ? result.issues : [];
    const hasLineIssue = issues.some(issue => issue.lines.length > 0);
    const hasNeedTotalIssue = issues.some(issue => issue.kind === 'needTotal');
    const fields = [
        { kind: 'places', label: text.placesLabel, value: places, change: setPlaces },
        { kind: 'tankNeed', label: text.tankLabel, value: tank, change: setTank },
        { kind: 'healerNeed', label: text.healerLabel, value: healer, change: setHealer },
    ];
    const tryExample = () => {
        setPlaces('6');
        setTank('1');
        setHealer('1');
        setDraft(text.examplePlayers);
        input.current?.focus();
    };

    return (
        <section className='agenda-stack agenda-stack--loose fair-bench'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <div className='agenda-stack agenda-stack--tight'>
                <div className='fair-bench__numbers'>
                    {fields.map(({ kind, label, value, change }) => <div key={kind} className='agenda-stack agenda-stack--tight'>
                        <label htmlFor={`${id}-${kind}`}>{label}</label>
                        <TextInput id={`${id}-${kind}`} value={value} onChange={change} inputMode='numeric' autoComplete='off'
                            invalid={hasNeedTotalIssue || issues.some(issue => issue.kind === kind)} aria-describedby={`${id}-notes`} />
                    </div>)}
                </div>
                <small className='agenda-secondary'>{text.needsHelp}</small>
                <label htmlFor={id}>{text.input}</label>
                <TextArea id={id} ref={input} className='fair-bench__draft' rows={6} value={draft} onChange={setDraft} invalid={hasLineIssue}
                    aria-describedby={`${id}-help ${id}-notes`} />
                <small id={`${id}-help`} className='agenda-secondary'>{text.help}</small>
                <div id={`${id}-notes`} role='status'>
                    {issues.length > 0 && <ul className='agenda-list agenda-wrap'>
                        {issues.map(({ kind, lines }) => <li key={`${kind}-${lines.join('-')}`}>
                            {fillTemplate(text[kind], {
                                lines: lines.join(', '), players: maxPlayers, places: maxPlaces, count: maxCount,
                                length: maxNameCharacters, bytes: maxNameBytes,
                            })}
                        </li>)}
                    </ul>}
                    {hasLineIssue && <p className='agenda-text'>{text.fixLines}</p>}
                </div>
                {!draft.trim() && <div><Button variant='outline' onClick={tryExample}>{text.example}</Button></div>}
            </div>
            {result.state === 'empty' && <p className='agenda-text agenda-secondary'>{text.empty}</p>}
            {result.state === 'ready' && <FairBenchPlanView plan={result.plan} />}
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
