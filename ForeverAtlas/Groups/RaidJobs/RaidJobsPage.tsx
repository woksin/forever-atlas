// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { fillTemplate } from '../../Localization/fillTemplate';
import { maxJobs, maxNameCharacters, maxNeed, maxPlayers } from './raidJobInput';
import { planRaidJobs } from './raidJobs';
import { RaidJobsPlanView } from './RaidJobsPlanView';
import { raidJobsText } from './raidJobsText';
import '../../Agenda/agenda.css';
import './RaidJobsPage.css';

/** The draft and all of its results stay in the page. */
export const RaidJobsPage = () => {
    const text = useTranslation(raidJobsText);
    const id = useId();
    const input = useRef<HTMLTextAreaElement>(null);
    const [draft, setDraft] = useState('');
    const result = planRaidJobs(draft);
    const invalid = result.state === 'invalid';
    const tryExample = () => {
        setDraft(text.exampleJobs);
        input.current?.focus();
    };

    return (
        <section className='agenda-stack agenda-stack--loose raid-jobs'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <div className='agenda-stack agenda-stack--tight'>
                <label htmlFor={id}>{text.input}</label>
                <TextArea id={id} ref={input} className='raid-jobs__draft' rows={6} value={draft} onChange={setDraft} invalid={invalid}
                    aria-describedby={`${id}-help ${id}-notes`} />
                <small id={`${id}-help`} className='agenda-secondary'>{text.help}</small>
                <div id={`${id}-notes`} role='status'>
                    {invalid && <>
                        <ul className='agenda-list agenda-wrap'>
                            {result.issues.map(({ kind, lines }) => <li key={`${kind}-${lines.join('-')}`}>
                                {fillTemplate(text[kind], { lines: lines.join(', '), jobs: maxJobs, players: maxPlayers, need: maxNeed, length: maxNameCharacters })}
                            </li>)}
                        </ul>
                        <p className='agenda-text'>{text.fixLines}</p>
                    </>}
                </div>
                {!draft.trim() && <div><Button variant='outline' onClick={tryExample}>{text.example}</Button></div>}
            </div>
            {result.state === 'empty' && <p className='agenda-text agenda-secondary'>{text.empty}</p>}
            {result.state === 'ready' ? <RaidJobsPlanView plan={result.plan} /> : <p className='agenda-text agenda-secondary'>{text.scope}</p>}
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
