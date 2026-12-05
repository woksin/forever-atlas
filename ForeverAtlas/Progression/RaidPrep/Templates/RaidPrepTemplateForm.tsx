// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId, useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { CharacterOption } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { RaidPrepOverview } from '../Readiness/Readiness';
import { SaveRaidPrepTemplate } from './Templates';

type RaidPrepTemplate = RaidPrepOverview['templates'][number];

interface ItemDraft {
    key: string;
    itemId: string;
    itemName: string;
    quantity: string;
    characterId: string;
    role: string;
}

interface ManualDraft { key: string; text: string; }

const newKey = () => Guid.create().toString();
const emptyItem = (): ItemDraft => ({ key: newKey(), itemId: '', itemName: '', quantity: '1', characterId: '', role: '' });

const positiveInteger = (input: string, max: number) => /^\d+$/.test(input) && Number(input) > 0 && Number(input) <= max;

const TemplateItemRow = ({ item, number, characters, onChange, onRemove }: {
    item: ItemDraft; number: number; characters: readonly CharacterOption[]; onChange: (change: Partial<ItemDraft>) => void; onRemove: () => void;
}) => (
    <Box component='fieldset' sx={{ m: 0, p: 1.5, border: 1, borderColor: 'divider', borderRadius: 1, minWidth: 0 }}>
        <Typography component='legend' variant='subtitle2'>Item row {number}</Typography>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'flex-start' }}>
            <TextField size='small' label='Item ID' value={item.itemId} required onChange={e => onChange({ itemId: e.target.value })}
                error={!!item.itemId && !positiveInteger(item.itemId, 2_147_483_647)} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
            <TextField size='small' label='Display name (optional)' value={item.itemName} onChange={e => onChange({ itemName: e.target.value })}
                helperText='Blank uses the Atlas fixture label or Item #ID.' slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' label='Required quantity' value={item.quantity} required onChange={e => onChange({ quantity: e.target.value })}
                error={!!item.quantity && !positiveInteger(item.quantity, 1_000_000)} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
            <TextField select size='small' label='Applies to character' value={item.characterId} onChange={e => onChange({ characterId: e.target.value })} sx={{ minWidth: 165 }}>
                <MenuItem value=''>Any character</MenuItem>
                {characters.map(character => <MenuItem key={character.id} value={character.id}>{character.name}</MenuItem>)}
                {item.characterId && !characters.some(character => character.id === item.characterId) && <MenuItem value={item.characterId}>Unknown character</MenuItem>}
            </TextField>
            <TextField size='small' label='Applies to role (optional)' value={item.role} onChange={e => onChange({ role: e.target.value })}
                slotProps={{ htmlInput: { maxLength: 60 } }} />
            <Button type='button' onClick={onRemove} aria-label={`Remove item row ${number}`}>Remove item</Button>
        </Stack>
    </Box>
);

const TemplateEditor = ({ workspaceId, template, characters }: { workspaceId: Guid; template?: RaidPrepTemplate; characters: readonly CharacterOption[] }) => {
    const [command, setValues] = SaveRaidPrepTemplate.use();
    const runner = useCommandRunner();
    const [name, setName] = useState(template?.name ?? '');
    const [items, setItems] = useState<ItemDraft[]>(() => template?.items.map(item => ({
        key: newKey(), itemId: String(item.itemId), itemName: item.itemName, quantity: String(item.requiredQuantity),
        characterId: item.characterId?.toString() ?? '', role: item.role ?? '',
    })) ?? []);
    const [manual, setManual] = useState<ManualDraft[]>(() => template?.manualItems.map(text => ({ key: newKey(), text })) ?? []);
    const [saved, setSaved] = useState(false);
    const valid = !!name.trim() && items.length + manual.length > 0 && manual.every(item => item.text.trim()) &&
        items.every(item => positiveInteger(item.itemId, 2_147_483_647) && positiveInteger(item.quantity, 1_000_000));

    const save = async (event: FormEvent<HTMLFormElement>) => {
        event.preventDefault();
        if (!valid || runner.busy) return;
        setSaved(false);
        const success = await runner.run(() => {
            setValues({ workspaceId, templateId: template?.id ?? Guid.create(), name, manualItems: manual.map(item => item.text), items: items.map(item => ({
                itemId: Number(item.itemId), itemName: item.itemName, requiredQuantity: Number(item.quantity),
                characterId: item.characterId ? Guid.parse(item.characterId) : undefined, role: item.role,
            })) });
            return command.execute();
        }, 'The checklist template could not be saved.');
        if (!success) return;
        setSaved(true);
        if (!template) { setName(''); setItems([]); setManual([]); }
    };

    return (
        <Stack component='form' spacing={1.5} onSubmit={save}>
            <TextField size='small' label='Template name' value={name} required onChange={e => setName(e.target.value)} slotProps={{ htmlInput: { maxLength: 80 } }} />
            {items.map((item, index) => <TemplateItemRow key={item.key} item={item} number={index + 1} characters={characters}
                onChange={change => setItems(previous => previous.map(row => row.key === item.key ? { ...row, ...change } : row))}
                onRemove={() => setItems(previous => previous.filter(row => row.key !== item.key))} />)}
            {manual.map((item, index) => (
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} key={item.key}>
                    <TextField size='small' label={`Manual check ${index + 1}`} value={item.text} required fullWidth slotProps={{ htmlInput: { maxLength: 160 } }}
                        onChange={e => setManual(previous => previous.map(row => row.key === item.key ? { ...row, text: e.target.value } : row))} />
                    <Button type='button' aria-label={`Remove manual check ${index + 1}`} onClick={() => setManual(previous => previous.filter(row => row.key !== item.key))}>Remove</Button>
                </Stack>
            ))}
            <Stack direction='row' spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                <Button type='button' variant='outlined' disabled={items.length >= 50 || runner.busy} onClick={() => setItems(previous => [...previous, emptyItem()])}>Add item row</Button>
                <Button type='button' variant='outlined' disabled={manual.length >= 50 || runner.busy} onClick={() => setManual(previous => [...previous, { key: newKey(), text: '' }])}>Add manual check</Button>
                <Button type='submit' variant='contained' disabled={!valid || runner.busy}>Save template</Button>
            </Stack>
            {saved && <Typography role='status'>Template saved.</Typography>}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Stack>
    );
};

export const RaidPrepTemplateForm = ({ workspaceId, templates, characters }: { workspaceId: Guid; templates: readonly RaidPrepTemplate[]; characters: readonly CharacterOption[] }) => {
    const titleId = useId();
    const [selectedId, setSelectedId] = useState('');
    const selected = templates.find(template => template.id.toString() === selectedId);
    return (
        <Paper variant='outlined' component='section' aria-labelledby={titleId} sx={{ p: 2 }}>
            <Stack spacing={1.5}>
                <Typography component='h2' variant='h2' id={titleId}>Checklist templates</Typography>
                <Typography variant='body2' color='text.secondary'>Enter your own requirements. Role or character filters apply when you assign a template. Editing a template does not change existing assignments.</Typography>
                <TextField select size='small' label='Template to edit' value={selected ? selectedId : ''} onChange={e => setSelectedId(e.target.value)}>
                    <MenuItem value=''>New template</MenuItem>
                    {templates.map(template => <MenuItem key={template.id.toString()} value={template.id.toString()}>{template.name}</MenuItem>)}
                </TextField>
                <TemplateEditor key={selected?.id.toString() ?? 'new'} workspaceId={workspaceId} template={selected} characters={characters} />
            </Stack>
        </Paper>
    );
};
