// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { CashDirection } from '../../CashDirection';
import { FormAction, FormRow } from '../../../Design/FormRow';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { gdkpText } from '../gdkpText';
import type { GdkpCashRow } from '../Listing/Listing';
import { RecordGdkpCash } from './Recording';
import { GdkpCashFormViewModel } from './GdkpCashFormViewModel';
import { ReviseGdkpCash } from '../Revising/Revising';
import '../../Ledger.css';

interface GdkpCashFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    entry?: GdkpCashRow;
    close?: () => void;
}

const CharacterPicker = ({ characters, value, change }: { characters: CharacterNames; value: string; change: (value: string) => void }) => {
    const text = useTranslation(gdkpText);
    const missing = value && !characters.options.some(option => option.id === value);
    return (
        <LabeledDropdown width='170px' label={text.character} value={value} onChange={change} options={[
            { value: '', label: text.account },
            ...(missing ? [{ value, label: characters.nameOf(value) }] : []),
            ...characters.options.map(option => ({ value: option.id, label: option.name })),
        ]} />
    );
};

export const GdkpCashForm = withViewModel<GdkpCashFormViewModel, GdkpCashFormProps>(GdkpCashFormViewModel, ({ viewModel: form, props }) => {
    const { workspaceId, characters, entry, close } = props;
    const text = useTranslation(gdkpText);
    const [record] = RecordGdkpCash.use();
    const [revise] = ReviseGdkpCash.use();
    const dateId = useId();
    const error = form.feedback.errors.join(' ');

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        if (!await form.save(workspaceId, entry, record, revise, text.saveFailed)) return;
        if (close) close();
        else form.stayOpen();
    };

    return (
        <form aria-label={entry ? text.editTitle : text.add} onSubmit={submit} className='ledger-form'>
            <FormRow>
                <LabeledTextInput autoFocus={!!entry} label={text.raid} value={form.raid} onChange={value => { form.raid = value; }} required maxLength={120} />
                <div className='labeled-field'>
                    <label htmlFor={dateId}>{text.date}<span className='labeled-field__required' aria-hidden='true'> *</span></label>
                    <input id={dateId} type='date' value={form.raidDate} onChange={event => { form.raidDate = event.target.value; }} required />
                </div>
                <CharacterPicker characters={characters} value={form.characterId} change={value => { form.characterId = value; }} />
                <LabeledDropdown width='170px' label={text.direction} value={String(form.direction)} onChange={next => { form.direction = Number(next) as CashDirection; }} options={[
                    { value: String(CashDirection.income), label: text.received },
                    { value: String(CashDirection.expense), label: text.paid },
                ]} />
                <LabeledTextInput required label={text.amount} value={form.gold} onChange={value => { form.gold = value; }} invalid={!!form.gold && !form.hasValidAmount}
                    help={text.amountHint} inputMode='decimal' />
                <FormAction><Button type='submit' variant='solid' disabled={!form.isValid || form.feedback.busy}>{entry ? text.save : text.add}</Button></FormAction>
                {close && <FormAction><Button variant='ghost' disabled={form.feedback.busy} onClick={close}>{text.cancel}</Button></FormAction>}
            </FormRow>
            {error && <Message severity='error' text={error} className='ledger-form__wide' />}
            {form.saved && <p role='status' className='ledger-body-small ledger-form__wide'>{text.saved}</p>}
        </form>
    );
});
