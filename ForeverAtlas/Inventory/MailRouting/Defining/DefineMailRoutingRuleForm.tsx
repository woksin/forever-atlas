// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import type { SectionSign } from '../../../Design/fold';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { DefineMailRoutingRule } from './Defining';
import { useRuleFields } from '../MailRoutingRuleFields';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { DefineMailRoutingRuleFormViewModel } from './DefineMailRoutingRuleFormViewModel';
import { inventoryText } from '../../inventoryText';
import '../../inventory.css';

/** Adds one routing rule. */
export const DefineMailRoutingRuleForm = withViewModel<DefineMailRoutingRuleFormViewModel, { workspaceId: Guid; characters: CharacterNames; onSign: (sign: SectionSign) => void }>(DefineMailRoutingRuleFormViewModel, ({ viewModel: form, props: { workspaceId, characters, onSign } }) => {
    const { form: text } = useTranslation(inventoryText).mail;
    const [define] = DefineMailRoutingRule.use();
    const { fields, input, clearItems, dirty } = useRuleFields(workspaceId, characters);

    const sign = form.error ? 'problem' : dirty ? 'unsaved' : undefined;
    useEffect(() => {
        onSign(sign);
        return () => onSign(undefined);
    }, [onSign, sign]);

    const submit = async () => {
        if (!input) return;
        const done = await form.define(define, workspaceId as never, input, text.addFailed);
        if (done) clearItems();
    };

    return (
        <form className='inventory-stack inventory-stack--roomy' onSubmit={event => { event.preventDefault(); void submit(); }}>
            <h3 className='inventory-title'>{text.addTitle}</h3>
            {fields}
            <div className='inventory-form-actions'>
                <Button type='submit' disabled={form.busy || !input}>{text.addSubmit}</Button>
            </div>
            {form.error && <Message severity='error' text={form.error} />}
        </form>
    );
});
