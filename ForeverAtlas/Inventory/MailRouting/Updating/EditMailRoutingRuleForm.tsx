// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import type { SectionSign } from '../../../Design/fold';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { UpdateMailRoutingRule } from './Updating';
import { type RuleInput, useRuleFields } from '../MailRoutingRuleFields';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { EditMailRoutingRuleFormViewModel } from './EditMailRoutingRuleFormViewModel';
import { inventoryText } from '../../inventoryText';
import '../../inventory.css';

export interface EditMailRoutingRuleFormProps {
    workspaceId: Guid;
    ruleId: Guid;
    /** The rule as it is stored now. Read once, when the form opens. */
    rule: RuleInput;
    characters: CharacterNames;
    onClose: () => void;
    onSign: (sign: SectionSign) => void;
}

/** Changes one routing rule in place. The rule keeps its position among rules of the same priority. */
export const EditMailRoutingRuleForm = withViewModel<EditMailRoutingRuleFormViewModel, EditMailRoutingRuleFormProps>(EditMailRoutingRuleFormViewModel, ({ viewModel: form, props: { workspaceId, ruleId, rule, characters, onClose, onSign } }) => {
    const { form: text } = useTranslation(inventoryText).mail;
    const [update] = UpdateMailRoutingRule.use();
    const { fields, input, dirty } = useRuleFields(workspaceId, characters, rule);

    const sign = form.error ? 'problem' : dirty ? 'unsaved' : undefined;
    useEffect(() => {
        onSign(sign);
        return () => onSign(undefined);
    }, [onSign, sign]);

    const submit = async () => {
        if (!input) return;
        const done = await form.update(update, ruleId as never, input, text.editFailed);
        if (done) onClose();
    };

    return (
        <form className='inventory-stack inventory-stack--roomy inventory-stack--padded' onSubmit={event => { event.preventDefault(); void submit(); }}>
            <h3 className='inventory-title'>{text.editTitle}</h3>
            {fields}
            <div className='inventory-form-actions'>
                <Button type='submit' disabled={form.busy || !input}>{text.save}</Button>
                <Button variant='ghost' disabled={form.busy} onClick={onClose}>{text.cancel}</Button>
            </div>
            {form.error && <Message severity='error' text={form.error} />}
        </form>
    );
});
