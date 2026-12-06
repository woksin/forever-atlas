// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { characterRolesText } from '../../../Characters/Roster/Roles/characterRolesText';
import { roleOptions } from '../../../Characters/Roster/Roles/roleOptions';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { ItemPasteInput, type ItemPasteValue } from '../../ItemCatalog/Resolving/ItemPasteInput';
import type { RestockTemplate } from './Listing/Listing';
import { RemoveRestockTemplate } from './Removing/Removing';
import { SaveRestockTemplate } from './Saving/Saving';
import { restockTemplatesText } from './restockTemplatesText';

type TargetDraft = { itemId: number; quantity: string; note: string };
const validQuantity = (value: string) => /^\d+$/.test(value) && Number(value) >= 1 && Number(value) <= 1_000_000;

const TemplateTargets = ({ workspaceId, catalog, items, onChange, disabled }: {
    workspaceId: Guid; catalog: ItemNames; items: TargetDraft[]; onChange: (items: TargetDraft[]) => void; disabled: boolean;
}) => {
    const text = useTranslation(restockTemplatesText);
    const format = useMessageFormat();
    const label = (id: number) => {
        const name = catalog.get(id)?.name;
        return name ? `${name} (${id})` : `#${id}`;
    };
    const [picked, setPicked] = useState<ItemPasteValue>({ text: '' });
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

    return <Stack spacing={1}>
        {items.map(item => <Stack key={item.itemId} direction={{ xs: 'column', sm: 'row' }} spacing={1}>
            <Typography sx={{ flex: '1 1 auto', alignSelf: { sm: 'center' } }}>{label(item.itemId)}</Typography>
            <TextField size='small' label={text.quantity} value={item.quantity} disabled={disabled} error={!validQuantity(item.quantity)}
                slotProps={{ htmlInput: { inputMode: 'numeric' } }} onChange={event => update(item.itemId, { quantity: event.target.value })} />
            <TextField size='small' label={text.note} value={item.note} disabled={disabled} slotProps={{ htmlInput: { maxLength: 160 } }}
                onChange={event => update(item.itemId, { note: event.target.value })} />
            <Button size='small' disabled={disabled} onClick={() => onChange(items.filter(row => row.itemId !== item.itemId))}>
                {format.fill(text.removeItem, { item: label(item.itemId) })}
            </Button>
        </Stack>)}
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems='flex-start'>
            <ItemPasteInput workspaceId={workspaceId} label={text.pick} options={options} value={picked} onChange={changePick}
                disabled={disabled || items.length >= 50} />
            <Button disabled={disabled || items.length >= 50 || !picked.item || !!alreadyAdded} onClick={() => addTarget(picked)} sx={{ flexShrink: 0 }}>{text.addTarget}</Button>
        </Stack>
        {alreadyAdded && <Typography variant='body2' color='text.secondary'>{text.alreadyAdded}</Typography>}
    </Stack>;
};

export const RestockTemplateEditor = ({ workspaceId, template, classes, catalog, onClose }: {
    workspaceId: Guid; template?: RestockTemplate; classes: string[]; catalog: ItemNames; onClose: () => void;
}) => {
    const text = useTranslation(restockTemplatesText);
    const roles = useTranslation(characterRolesText);
    const [name, setName] = useState(template?.name ?? '');
    const [characterClass, setClass] = useState(template?.class ?? '');
    const [role, setRole] = useState(template?.role?.toString() ?? '');
    const [items, setItems] = useState<TargetDraft[]>(() => template?.items.map(item => ({
        itemId: item.itemId, quantity: String(item.targetQuantity), note: item.note ?? '',
    })) ?? []);
    const [confirming, setConfirming] = useState(false);
    const [save, setSave] = SaveRestockTemplate.use();
    const [remove, setRemove] = RemoveRestockTemplate.use();
    const saving = useCommandRunner(text.saveFailed);
    const removing = useCommandRunner(text.removeFailed);
    const busy = saving.busy || removing.busy;
    const classChoices = [...new Set([...classes, ...(characterClass ? [characterClass] : [])])];
    const valid = !!name.trim() && (!!characterClass || !!role) && items.length > 0 && items.length <= 50 &&
        items.every(item => validQuantity(item.quantity) && catalog.has(item.itemId));

    const submit = async () => {
        if (await saving.run(() => {
            setSave({ workspaceId, templateId: template?.id ?? Guid.create(), name, class: characterClass || undefined,
                role: roleOptions.find(option => String(option.value) === role)?.value,
                items: items.map(item => ({ itemId: item.itemId, targetQuantity: Number(item.quantity), note: item.note })),
            });
            return save.execute();
        })) onClose();
    };
    const deleteTemplate = async () => {
        if (template && await removing.run(() => {
            setRemove({ workspaceId, templateId: template.id });
            return remove.execute();
        })) onClose();
    };

    return <Stack spacing={1.5}>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
            <TextField size='small' required label={text.name} value={name} disabled={busy} slotProps={{ htmlInput: { maxLength: 80 } }}
                onChange={event => setName(event.target.value)} />
            <TextField select size='small' label={text.characterClass} value={characterClass} disabled={busy} onChange={event => setClass(event.target.value)}>
                <MenuItem value=''>{text.anyClass}</MenuItem>
                {classChoices.map(choice => <MenuItem key={choice} value={choice}>{choice}</MenuItem>)}
            </TextField>
            <TextField select size='small' label={text.role} value={role} disabled={busy} onChange={event => setRole(event.target.value)}>
                <MenuItem value=''>{text.anyRole}</MenuItem>
                {roleOptions.map(option => <MenuItem key={option.label} value={String(option.value)}>{roles[option.label]}</MenuItem>)}
            </TextField>
        </Stack>
        <TemplateTargets workspaceId={workspaceId} catalog={catalog} items={items} onChange={setItems} disabled={busy} />
        {saving.errors.length > 0 && <Alert severity='error'>{text.saveFailed}</Alert>}
        {removing.errors.length > 0 && <Alert severity='error'>{text.removeFailed}</Alert>}
        {confirming && <Alert severity='warning'>{text.confirmRemove}</Alert>}
        <Stack direction='row' spacing={1} flexWrap='wrap'>
            {!confirming && <Button variant='contained' disabled={busy || !valid} onClick={() => void submit()}>{text.save}</Button>}
            <Button disabled={busy} onClick={confirming ? () => setConfirming(false) : onClose}>{text.cancel}</Button>
            {template && (confirming
                ? <Button key='confirm' color='error' disabled={busy} onClick={() => void deleteTemplate()}>{text.confirmDelete}</Button>
                : <Button key='remove' color='error' disabled={busy} onClick={() => setConfirming(true)}>{text.remove}</Button>)}
        </Stack>
    </Stack>;
};
