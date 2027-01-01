// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useEffect, useId, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import { Guid } from '@cratis/fundamentals';
import { Dropdown } from '@cratis/components/Dropdown';
import { Button, ComboBox } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { ItemNames } from '../../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { gearTargetText } from '../gearTargetText';
import { GearTargetFormViewModel, type ItemOption } from './GearTargetFormViewModel';
import { SetGearTarget } from './Setting';
import '../../../../Design/LabeledField.css';
import { FormAction, FormRow } from '../../../../Design/FormRow';
import '../../Gear.css';
import type { SectionSign } from '../../../../Design/fold';
import { FoldedSection } from '../../../../Design/FoldedSection';

type GearTargetFormProps = { workspaceId: Guid; characterId: Guid; names: ItemNames; startsOpen: boolean; onSignChange?: (sign: SectionSign) => void };

const GearTargetFormView = ({ viewModel, props: { workspaceId, characterId, names, startsOpen, onSignChange } }: IViewContext<GearTargetFormViewModel, GearTargetFormProps>) => {
    const text = useTranslation(gearTargetText);
    const { fill } = useMessageFormat();
    const slotId = useId();
    const itemFieldId = useId();
    const itemHelpId = `${itemFieldId}-help`;
    // React restores controlled inputs at event exit, before Arc's deferred observation, so the typed text is mirrored here.
    const [input, setInput] = useState(() => viewModel.input);
    const [command] = SetGearTarget.use();
    const catalog = useMemo(() => viewModel.catalogOptions(names), [viewModel, names]);
    const optionLabel = (option: ItemOption) => fill(text.itemOption, { name: option.name, id: option.id });
    const options = viewModel.suggestions(catalog, optionLabel).map(option => ({ key: String(option.id), label: optionLabel(option) }));
    const { saving, itemId } = viewModel;
    const [choice, setChoice] = useState<boolean>();

    const type = (value: string) => {
        setInput(value);
        viewModel.type(value, id => optionLabel({ id, name: names.get(id)?.name ?? '' }));
    };
    const save = async (event: FormEvent) => {
        event.preventDefault();
        // Saving the first target must not close the form on someone adding several.
        setChoice(true);
        if (await viewModel.save(command, workspaceId, characterId, text.saveFailed)) setInput('');
    };

    const sign = saving.errors.length ? 'problem' : input ? 'unsaved' : undefined;
    useEffect(() => onSignChange?.(sign), [onSignChange, sign]);

    return <FoldedSection title={text.formTitle} level='h3' hasData={startsOpen} choice={choice} onChoose={setChoice} sign={sign}
        className='gear-fold' summaryClassName='gear-fold__summary' titleClassName='gear-heading gear-fold__title' bodyClassName='gear-stack'>
        <form className='gear-stack' onSubmit={save}>
            {!!saving.errors.length && <Message severity='error' text={text.saveFailed} />}
            <FormRow columnWidth='280px'>
                <div className='labeled-field'>
                    <label id={`${slotId}-label`} htmlFor={slotId}>{text.slot}</label>
                    <Dropdown<number | null> id={slotId} aria-labelledby={`${slotId}-label`} placeholder='' value={viewModel.slot} disabled={saving.busy}
                        onChange={value => { viewModel.slot = value ?? viewModel.slot; }}
                        options={Object.entries(text.slots).map(([id, label]) => ({ value: Number(id), label }))} />
                </div>
                <div className='labeled-field'>
                    <label htmlFor={itemFieldId}>{text.item}</label>
                    <ComboBox id={itemFieldId} filter='none' allowFreeText options={options} disabled={saving.busy}
                        value={viewModel.picked === undefined ? null : String(viewModel.picked)} inputValue={input}
                        onInputChange={type} onChange={key => viewModel.pick(key)}
                        aria-describedby={itemHelpId} />
                    <small id={itemHelpId} className='labeled-field__help'>{names.get(itemId)?.name ?? text.idHint}</small>
                </div>
                <FormAction><Button type='submit' disabled={!viewModel.canSave}>{text.add}</Button></FormAction>
            </FormRow>
        </form>
    </FoldedSection>;
};

export const GearTargetForm = withViewModel(GearTargetFormViewModel, GearTargetFormView);
