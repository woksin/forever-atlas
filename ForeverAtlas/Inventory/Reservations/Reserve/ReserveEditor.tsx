// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, NumberInput, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { SetItemReserve } from './Reserve';
import { ReserveEditorViewModel } from './ReserveEditorViewModel';
import { inventoryText } from '../../inventoryText';
import '../../inventory.css';

export interface ReserveEditorProps {
    workspaceId: Guid;
    itemId: number;
    quantity: number;
    earmark: string;
}

/**
 * Sets how many units of one item the workspace keeps back and what they are for. Zero with no label clears it.
 * Give it a key per item so the fields start from that item's reserve.
 */
export const ReserveEditor = withViewModel<ReserveEditorViewModel, ReserveEditorProps>(ReserveEditorViewModel, ({ viewModel: editor, props: { workspaceId, itemId } }) => {
    const { reserve: text, common } = useTranslation(inventoryText);
    const [command] = SetItemReserve.use();
    const earmarkId = useId();
    const amountId = useId();
    const { isValid, busy, saving: { succeeded, errors } } = editor;

    return (
        <div className='inventory-stack inventory-stack--tight'>
            <div className='inventory-form-actions inventory-form-actions--start'>
                <div className='inventory-field inventory-field--number'>
                    <label className='inventory-field__label' htmlFor={amountId}>{text.amountLabel}</label>
                    <NumberInput id={amountId} value={editor.amount} onChange={amount => editor.setAmount(amount)} maximumFractionDigits={20}
                        invalid={!isValid} description={isValid ? text.amountHelp : undefined} errorMessage={text.amountInvalid} />
                </div>
                <div className='inventory-field inventory-field--grow'>
                    <label className='inventory-field__label' htmlFor={earmarkId}>{text.earmarkLabel}</label>
                    <TextInput id={earmarkId} value={editor.label} onChange={label => editor.setLabel(label)} maxLength={120} />
                </div>
                <Button onClick={() => void editor.save(command, workspaceId, itemId, text.saveFailed)} disabled={busy || !isValid}>{busy ? common.saving : text.save}</Button>
            </div>
            {succeeded && <div role='alert'><Message severity='success' text={text.recorded} live={false} /></div>}
            {errors.map(error => <Message key={error} severity='error' text={error} />)}
        </div>
    );
});
