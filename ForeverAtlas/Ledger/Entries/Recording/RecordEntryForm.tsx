// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { ledgerText } from '../../ledgerText';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { useLedgerLabels } from '../../useLedgerLabels';
import { RecordLedgerEntry } from './Recording';
import { CashDirection } from '../../CashDirection';
import { LedgerCategory } from '../../LedgerCategory';
import { CharacterNames } from '../../../Farming/useCharacterNames';
import { RecordEntryFormViewModel } from './RecordEntryFormViewModel';
import '../../Ledger.css';

interface RecordEntryFormProps {
    workspaceId: string;
    characters: CharacterNames;
    initialCharacterId?: string;
    autoFocus?: boolean;
    /** Values to start the draft with; the user still reviews and submits. */
    prefill?: { direction: 'income' | 'expense'; amountText: string; description: string };
    onSaved?: () => void;
}

/** Manual entry of a cash movement that actually happened. */
export const RecordEntryForm = withViewModel<RecordEntryFormViewModel, RecordEntryFormProps>(RecordEntryFormViewModel, ({ viewModel: form, props }) => {
    const { workspaceId, characters, autoFocus, onSaved } = props;
    const { record: text } = useTranslation(ledgerText);
    const { categoryLabels } = useLedgerLabels();
    const [command] = RecordLedgerEntry.use();
    const whenId = useId();
    const error = form.feedback.errors.join(' ');

    const record = async () => {
        if (await form.record(command, workspaceId, text.failed)) onSaved?.();
    };

    return (
        <div className='ledger-form'>
            <LabeledDropdown width='170px' label={text.character} value={form.characterId} onChange={value => { form.characterId = value; }} options={[
                { value: '', label: text.account },
                ...characters.options.map(option => ({ value: option.id, label: option.name })),
            ]} />
            <LabeledDropdown width='170px' label={text.direction} value={String(form.direction)} onChange={next => { form.direction = Number(next) as CashDirection; }} options={[
                { value: String(CashDirection.income), label: text.income },
                { value: String(CashDirection.expense), label: text.expense },
            ]} />
            <LabeledDropdown width='170px' label={text.category} value={String(form.category)} onChange={next => { form.category = Number(next) as LedgerCategory; }}
                options={Object.entries(categoryLabels).filter(([value]) => ![LedgerCategory.gdkp, LedgerCategory.groupSplitPayout].includes(Number(value))).map(([value, label]) => ({ value, label }))} />
            <LabeledTextInput autoFocus={autoFocus} label={text.amount} value={form.amountText} onChange={value => { form.amountText = value; }} invalid={!!form.amountText && !form.amount} width='140px' help={text.amountHelp} inputMode='decimal' />
            <div className='labeled-field'>
                <label htmlFor={whenId}>{text.happened}</label>
                <input id={whenId} className='ledger-form__native' type='datetime-local' value={form.whenText} onChange={e => { form.whenText = e.target.value; }}
                    aria-invalid={!form.happenedAt || undefined} />
            </div>
            <LabeledTextInput label={text.description} value={form.description} onChange={value => { form.description = value; }} className='ledger-form__description' maxLength={300} />
            <Button variant='solid' disabled={form.feedback.busy || !form.isValid} onClick={record}>{text.submit}</Button>
            <p role='status' className='ledger-body-small ledger-form__wide'>{form.recorded ? text.recorded : ''}</p>
            {error && <Message severity='error' text={error} className='ledger-form__wide' />}
        </div>
    );
});
