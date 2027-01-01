// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Button, TextArea } from '@cratis/components/Common';
import { fillTemplate } from '../../Localization/fillTemplate';
import { maxNameBytes } from '../FairBench/fairBenchInput';
import { maxNameCharacters } from '../RaidJobs/raidJobInput';
import { SettleUpPlanView } from './SettleUpPlanView';
import { planSettleUp } from './settleUp';
import { maxPaymentGold, maxPayments } from './settleUpInput';
import { maxPlayers, minPlayers } from './settleUpPlayers';
import { settleUpText } from './settleUpText';
import '../../Agenda/agenda.css';
import './SettleUpPage.css';

/** The draft and all of its results stay in the page. */
export const SettleUpPage = () => {
    const text = useTranslation(settleUpText);
    const locale = useLocale()?.formatLocale;
    const id = useId();
    const input = useRef<HTMLTextAreaElement>(null);
    const [players, setPlayers] = useState('');
    const [payments, setPayments] = useState('');
    const result = planSettleUp(players, payments);
    const issues = result.state === 'invalid' ? result.issues : [];
    const notes = [...new Set(issues.map(issue => {
        const issueText = fillTemplate(text[issue.kind], {
            length: maxNameCharacters, bytes: maxNameBytes, minPlayers, players: maxPlayers, payments: maxPayments,
            gold: maxPaymentGold.toLocaleString(locale), name: 'name' in issue ? issue.name : '',
        });
        const lineText = fillTemplate(text[issue.lines.length === 1 ? 'line' : 'lines'], { lines: issue.lines.join(', '), issue: issueText });
        return `${text[issue.field]} — ${lineText}`;
    }))];
    const tryExample = () => {
        setPlayers(text.examplePlayers);
        setPayments(text.examplePayments);
        input.current?.focus();
    };

    return (
        <section className='agenda-stack agenda-stack--loose settle-up'>
            <h1 className='agenda-title'>{text.title}</h1>
            <p className='agenda-text agenda-secondary'>{text.intro}</p>
            <div className='agenda-stack agenda-stack--tight'>
                <div className='settle-up__inputs'>
                    <div className='agenda-stack agenda-stack--tight'>
                        <label htmlFor={`${id}-players`}>{text.players}</label>
                        <TextArea id={`${id}-players`} ref={input} className='settle-up__draft' rows={5} value={players} onChange={setPlayers}
                            invalid={issues.some(issue => issue.field === 'players')} aria-describedby={`${id}-players-help ${id}-notes`} />
                        <small id={`${id}-players-help`} className='agenda-secondary'>
                            {fillTemplate(text.playersHelp, { min: minPlayers, max: maxPlayers })}
                        </small>
                    </div>
                    <div className='agenda-stack agenda-stack--tight'>
                        <label htmlFor={`${id}-payments`}>{text.payments}</label>
                        <TextArea id={`${id}-payments`} className='settle-up__draft' rows={5} value={payments} onChange={setPayments}
                            invalid={issues.some(issue => issue.field === 'payments')} aria-describedby={`${id}-payments-help ${id}-notes`} />
                        <small id={`${id}-payments-help`} className='agenda-secondary'>{text.paymentsHelp}</small>
                    </div>
                </div>
                <div id={`${id}-notes`} role='status'>
                    {notes.length > 0 && <>
                        <ul className='agenda-list agenda-wrap'>{notes.map(note => <li key={note}>{note}</li>)}</ul>
                        <p className='agenda-text'>{text.fixLines}</p>
                    </>}
                </div>
                {!players.trim() && !payments.trim() && <div><Button variant='outline' onClick={tryExample}>{text.example}</Button></div>}
            </div>
            {result.state === 'empty' && <p className='agenda-text agenda-secondary'>{text.empty}</p>}
            {result.state === 'ready' && <SettleUpPlanView plan={result.plan} />}
            <p className='agenda-text agenda-secondary'>{text.local}</p>
        </section>
    );
};
