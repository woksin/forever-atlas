// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { Button, NumberInput, Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { AccountCapsInWorkspace } from './Observing/Observing';
import { SetInstanceEntryCap } from './Capping/Capping';
import { SetInstanceEntryDailyCap } from './DailyCapping/DailyCapping';
import '../../Design/LabeledField.css';
import { FormAction, FormRow } from '../../Design/FormRow';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../Design/LabeledTextInput';
import { InstanceExitWindows } from './Exits/InstanceExitWindows';
import { InstanceCapSummary } from './InstanceCapSummary';
import { InstanceTrackerViewModel } from './InstanceTrackerViewModel';
import { LogInstanceEntry } from './Logging/Logging';
import { HourlyCapInWorkspace } from './Tracking/Tracking';
import { useInstanceCapText } from './useInstanceCapText';
import { CharacterNames } from '../../Farming/useCharacterNames';
import { formatInstant, fromLocalInput, toLocalInput } from '../../Farming/money';
import { agendaText } from '../agendaText';
import { fillTemplate } from '../../Localization/fillTemplate';
import '../agenda.css';

/** Observed entries by account, with a separate manual log and optional player limits. */
export const InstanceTracker = withViewModel<InstanceTrackerViewModel, { workspaceId: string; characters: CharacterNames; now: Date }>(InstanceTrackerViewModel, ({ viewModel: runner, props: { workspaceId, characters, now } }) => {
    const [result] = HourlyCapInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [accountCaps] = AccountCapsInWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const [log] = LogInstanceEntry.use();
    const [setCap] = SetInstanceEntryCap.use();
    const [setDailyCap] = SetInstanceEntryDailyCap.use();
    const comparison = useInstanceCapText();
    const { instances: text, until } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const when = (value: Date | string | undefined) => formatInstant(value, until.unknown, locale);
    const fieldId = useId();
    const [characterId, setCharacterId] = useState('');
    const [instance, setInstance] = useState('');
    const [enteredText, setEnteredText] = useState('');
    const [capValueInput, setCapValueInput] = useState<number | null>(null);
    const [dailyInput, setDailyInput] = useState<number | null>(null);
    const cap = result.data?.[0];
    const imported = accountCaps.data ?? [];
    const enteredAt = fromLocalInput(enteredText) ?? now;
    const capValue = capValueInput ?? Number.NaN;
    const dailyValue = dailyInput ?? Number.NaN;
    const player = cap?.estimate?.scenarios.find(scenario => !scenario.sourceUrl);

    const logEntry = async () => {
        if (!characterId || !instance.trim()) return;
        const done = await runner.log(log, workspaceId, characterId, instance, enteredAt, text.logFailed);
        if (done) setInstance('');
    };

    const saveCap = async () => {
        if (!validCap(capValue)) return;
        const done = await runner.setHourlyCap(setCap, workspaceId, capValue, text.capFailed);
        if (done) setCapValueInput(null);
    };

    const saveDailyCap = async () => {
        if (!validCap(dailyValue)) return;
        const done = await runner.setDailyCap(setDailyCap, workspaceId, dailyValue, text.capFailed);
        if (done) setDailyInput(null);
    };

    return (
        <Surface as='section' aria-labelledby='instance-tracker-title' className='agenda-panel agenda-panel--loose'>
            <h2 id='instance-tracker-title' className='agenda-heading'>{text.title}</h2>
            <p className='agenda-text agenda-secondary'>{text.note}</p>
            {imported.length === 0 && <p className='agenda-text agenda-secondary'>{text.none}</p>}
            {imported.map(account => (
                <div key={`${account.source}:${account.accountAlias}`}>
                    <p className='agenda-text'>
                        {fillTemplate(text.account, { source: comparison.source(account.source.toString()), alias: account.accountAlias.toString().slice(-8) })}
                    </p>
                    <InstanceCapSummary estimate={account.estimate} />
                    {account.observedAt && <span className='agenda-caption agenda-secondary'>{fillTemplate(text.observed, { when: when(account.observedAt) })}</span>}
                </div>
            ))}
            <InstanceExitWindows workspaceId={workspaceId} />
            {cap && (
                <div>
                    <p className='agenda-text'>{text.manualLog}</p>
                    <InstanceCapSummary estimate={cap.estimate} />
                </div>
            )}
            <FormRow>
                <LabeledDropdown label={text.character} value={characterId} onChange={setCharacterId}
                    options={characters.options.map(option => ({ value: option.id, label: option.name }))} />
                <LabeledTextInput label={text.instance} value={instance} onChange={setInstance} maxLength={96} />
                <div className='labeled-field'>
                    <label htmlFor={`${fieldId}-entered`}>{text.enteredAt}</label>
                    <input id={`${fieldId}-entered`} type='datetime-local' value={enteredText} onChange={e => setEnteredText(e.target.value)}
                        aria-describedby={`${fieldId}-entered-help`} />
                    <small id={`${fieldId}-entered-help`} className='labeled-field__help'>{fillTemplate(text.enteredAtHint, { now: toLocalInput(now).replace('T', ' ') })}</small>
                </div>
                <FormAction><Button variant='solid' disabled={runner.busy || !characterId || !instance.trim()} onClick={logEntry}>{text.log}</Button></FormAction>
            </FormRow>
            <FormRow>
                <div className='labeled-field'>
                    <label htmlFor={`${fieldId}-cap`}>{text.capLabel}</label>
                    <NumberInput id={`${fieldId}-cap`} value={capValueInput} onChange={setCapValueInput} maximumFractionDigits={20} useGrouping={false} placeholder={player?.entriesPerHour?.toString()} aria-describedby={`${fieldId}-cap-help`} />
                    <small id={`${fieldId}-cap-help`} className='labeled-field__help'>{text.capHint}</small>
                </div>
                <FormAction><Button variant='outline' disabled={runner.busy || !validCap(capValue)} onClick={saveCap}>{text.saveCap}</Button></FormAction>
                <div className='labeled-field'>
                    <label htmlFor={`${fieldId}-daily`}>{text.dailyCapLabel}</label>
                    <NumberInput id={`${fieldId}-daily`} value={dailyInput} onChange={setDailyInput} maximumFractionDigits={20} useGrouping={false} placeholder={player?.entriesPerDay?.toString()} aria-describedby={`${fieldId}-daily-help`} />
                    <small id={`${fieldId}-daily-help`} className='labeled-field__help'>{text.capHint}</small>
                </div>
                <FormAction><Button variant='outline' disabled={runner.busy || !validCap(dailyValue)} onClick={saveDailyCap}>{text.saveDailyCap}</Button></FormAction>
            </FormRow>
            {runner.error && <div role='alert'><Message severity='error' text={runner.error} live={false} /></div>}
        </Surface>
    );
});

const validCap = (value: number) => Number.isInteger(value) && value >= 1 && value <= 100;
