// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel, type IViewContext } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Message } from '@cratis/components/Display';
import { isUnsavedDraft, type SectionSign } from '../../../Design/fold';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { characterRolesText } from '../../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../../Characters/Roster/Roles/roleOptions';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { ItemPasteInput, type ItemPasteValue } from '../../ItemCatalog/Resolving/ItemPasteInput';
import type { RestockTemplate } from './Listing/Listing';
import { RemoveRestockTemplate } from './Removing/Removing';
import { SaveRestockTemplate } from './Saving/Saving';
import { restockTemplatesText } from './restockTemplatesText';
import { RestockTemplateEditorViewModel, validQuantity, type TargetDraft } from './RestockTemplateEditorViewModel';
import '../../inventory.css';

const TemplateTargets = ({ workspaceId, catalog, items, onChange, disabled, picked, setPicked }: {
    workspaceId: Guid; catalog: ItemNames; items: TargetDraft[]; onChange: (items: TargetDraft[]) => void; disabled: boolean;
    picked: ItemPasteValue; setPicked: (picked: ItemPasteValue) => void;
}) => {
    const text = useTranslation(restockTemplatesText);
    const format = useMessageFormat();
    const label = (id: number) => {
        const name = catalog.get(id)?.name;
        return name ? `${name} (${id})` : `#${id}`;
    };
    const targets = new Set(items.map(item => item.itemId));
    const options = [...catalog].filter(([id]) => !targets.has(id)).map(([itemId, { name }]) => ({ itemId, name }));
    const alreadyAdded = picked.item && targets.has(picked.item.itemId);
    const addTarget = (selection: ItemPasteValue) => {
        if (!selection.item || targets.has(selection.item.itemId)) return;
        onChange([...items, { itemId: selection.item.itemId, quantity: '1', note: '' }]);
        setPicked({ text: '' });
    };
    const changePick = (selection: ItemPasteValue) => {
        if (selection.item && !selection.kind) addTarget(selection);
        else setPicked(selection);
    };
    const update = (id: number, patch: Partial<TargetDraft>) => onChange(items.map(item => item.itemId === id ? { ...item, ...patch } : item));

    return <div className='inventory-stack inventory-stack--tight'>
        {items.map(item => <div key={item.itemId} className='inventory-form-row inventory-form-row--center'>
            <p className='inventory-field--grow'>{label(item.itemId)}</p>
            <LabeledTextInput label={text.quantity} value={item.quantity} disabled={disabled} invalid={!validQuantity(item.quantity)}
                inputMode='numeric' onChange={value => update(item.itemId, { quantity: value })} />
            <LabeledTextInput label={text.note} value={item.note} disabled={disabled} maxLength={160}
                onChange={value => update(item.itemId, { note: value })} />
            <Button size='small' variant='ghost' disabled={disabled} onClick={() => onChange(items.filter(row => row.itemId !== item.itemId))}>
                {format.fill(text.removeItem, { item: label(item.itemId) })}
            </Button>
        </div>)}
        <div className='inventory-form-row'>
            <ItemPasteInput workspaceId={workspaceId} label={text.pick} options={options} value={picked} onChange={changePick}
                disabled={disabled || items.length >= 50} />
            <Button disabled={disabled || items.length >= 50 || !picked.item || !!alreadyAdded} onClick={() => addTarget(picked)}>{text.addTarget}</Button>
        </div>
        {alreadyAdded && <p className='inventory-body inventory-secondary'>{text.alreadyAdded}</p>}
    </div>;
};

type RestockTemplateEditorProps = {
    workspaceId: Guid; template?: RestockTemplate; classes: string[]; catalog: ItemNames; onClose: () => void; onSign: (sign: SectionSign) => void;
};

function RestockTemplateEditorView({ viewModel, props: { workspaceId, template, classes, catalog, onClose, onSign } }:
    IViewContext<RestockTemplateEditorViewModel, RestockTemplateEditorProps>) {
    const text = useTranslation(restockTemplatesText);
    const roles = useTranslation(characterRolesText);
    const classId = useId();
    const roleId = useId();
    const [save, setSave] = SaveRestockTemplate.use();
    const [remove, setRemove] = RemoveRestockTemplate.use();
    const { characterClass, role, busy, confirming } = viewModel;
    // React restores controlled inputs at event exit, before Arc's deferred observation.
    const [name, setName] = useState(() => viewModel.name);
    const [items, setItems] = useState(() => viewModel.items.map(item => ({ ...item })));
    const [picked, setPicked] = useState<ItemPasteValue>({ text: '' });
    const [initial] = useState(() => ({ name, characterClass, role, items }));
    const sign = viewModel.saving.failed || viewModel.removing.failed ? 'problem'
        : picked.text || isUnsavedDraft({ name, characterClass, role, items }, [initial]) ? 'unsaved' : undefined;
    useEffect(() => {
        onSign(sign);
        return () => onSign(undefined);
    }, [onSign, sign]);
    const editName = (value: string) => {
        setName(value);
        viewModel.name = value;
    };
    const editTargets = (targets: TargetDraft[]) => {
        setItems(targets);
        viewModel.items = targets;
    };

    const submit = async () => {
        if (await viewModel.save(workspaceId, template?.id, save, setSave)) onClose();
    };
    const deleteTemplate = async () => {
        if (template && await viewModel.remove(workspaceId, template.id, remove, setRemove)) onClose();
    };

    return <div className='inventory-stack inventory-stack--roomy'>
        <div className='inventory-form-row'>
            <LabeledTextInput required label={text.name} value={name} disabled={busy} maxLength={80} onChange={editName} />
            <div className='inventory-field inventory-field--select'>
                <label className='inventory-field__label' id={`${classId}-label`} htmlFor={classId}>{text.characterClass}</label>
                <Dropdown<string | null> id={classId} aria-labelledby={`${classId}-label`} placeholder='' disabled={busy}
                    value={characterClass} onChange={value => { if (value != null) viewModel.characterClass = value; }}
                    options={[{ value: '', label: text.anyClass }, ...viewModel.classChoices(classes).map(choice => ({ value: choice, label: choice }))]} />
            </div>
            <div className='inventory-field inventory-field--select'>
                <label className='inventory-field__label' id={`${roleId}-label`} htmlFor={roleId}>{text.role}</label>
                <Dropdown<string | null> id={roleId} aria-labelledby={`${roleId}-label`} placeholder='' disabled={busy}
                    value={role} onChange={value => { if (value != null) viewModel.role = value; }}
                    options={[{ value: '', label: text.anyRole }, ...roleOptions.map(option => ({ value: String(option.value), label: roles[option.label] }))]} />
            </div>
        </div>
        <TemplateTargets workspaceId={workspaceId} catalog={catalog} items={items} onChange={editTargets} disabled={busy} picked={picked} setPicked={setPicked} />
        {viewModel.saving.failed && <Message severity='error' text={text.saveFailed} />}
        {viewModel.removing.failed && <Message severity='error' text={text.removeFailed} />}
        {confirming && <div role='alert'><Message severity='warn' live={false} text={text.confirmRemove} /></div>}
        <div className='inventory-form-actions'>
            {!confirming && <Button disabled={busy || !viewModel.isValid(catalog)} onClick={() => void submit()}>{text.save}</Button>}
            <Button variant='ghost' disabled={busy} onClick={confirming ? () => { viewModel.confirming = false; } : onClose}>{text.cancel}</Button>
            {template && (confirming
                ? <Button key='confirm' variant='ghost' severity='danger' disabled={busy} onClick={() => void deleteTemplate()}>{text.confirmDelete}</Button>
                : <Button key='remove' variant='ghost' severity='danger' disabled={busy} onClick={() => { viewModel.confirming = true; }}>{text.remove}</Button>)}
        </div>
    </div>;
}

export const RestockTemplateEditor = withViewModel(RestockTemplateEditorViewModel, RestockTemplateEditorView);
