// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId, useState } from 'react';
import { Alert, Box, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { CharacterOption } from '../../../Farming/useCharacterNames';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { RaidPrepOverview } from '../Readiness/Readiness';
import { raidPrepText } from '../raidPrepText';
import { SaveRaidPrepTemplate } from './Templates';
import { panelPadding } from '../../../Design/responsive';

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
}) => {
    const { template: text } = useTranslation(raidPrepText);
    return (
    <Box component='fieldset' sx={{ m: 0, p: 1.5, border: 1, borderColor: 'divider', borderRadius: 1, minWidth: 0 }}>
        <Typography component='legend' variant='subtitle2'>{fillTemplate(text.itemRow, { number })}</Typography>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'flex-start' }}>
            <TextField size='small' label={text.itemId} value={item.itemId} required onChange={e => onChange({ itemId: e.target.value })}
                error={!!item.itemId && !positiveInteger(item.itemId, 2_147_483_647)} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
            <TextField size='small' label={text.displayName} value={item.itemName} onChange={e => onChange({ itemName: e.target.value })}
                helperText={text.displayHelp} slotProps={{ htmlInput: { maxLength: 120 } }} />
            <TextField size='small' label={text.quantity} value={item.quantity} required onChange={e => onChange({ quantity: e.target.value })}
                error={!!item.quantity && !positiveInteger(item.quantity, 1_000_000)} slotProps={{ htmlInput: { inputMode: 'numeric' } }} />
            <TextField select size='small' label={text.appliesToCharacter} value={item.characterId} onChange={e => onChange({ characterId: e.target.value })} sx={{ minWidth: 165 }}>
                <MenuItem value=''>{text.anyCharacter}</MenuItem>
                {characters.map(character => <MenuItem key={character.id} value={character.id}>{character.name}</MenuItem>)}
                {item.characterId && !characters.some(character => character.id === item.characterId) && <MenuItem value={item.characterId}>{text.unknownCharacter}</MenuItem>}
            </TextField>
            <TextField size='small' label={text.appliesToRole} value={item.role} onChange={e => onChange({ role: e.target.value })}
                slotProps={{ htmlInput: { maxLength: 60 } }} />
            <Button type='button' onClick={onRemove} aria-label={fillTemplate(text.removeItemRow, { number })}>{text.removeItem}</Button>
        </Stack>
    </Box>
    );
};

const TemplateEditor = ({ workspaceId, template, characters }: { workspaceId: Guid; template?: RaidPrepTemplate; characters: readonly CharacterOption[] }) => {
    const { template: text } = useTranslation(raidPrepText);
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
        }, text.failure);
        if (!success) return;
        setSaved(true);
        if (!template) { setName(''); setItems([]); setManual([]); }
    };

    return (
        <Stack component='form' spacing={1.5} onSubmit={save}>
            <TextField size='small' label={text.name} value={name} required onChange={e => setName(e.target.value)} slotProps={{ htmlInput: { maxLength: 80 } }} />
            {items.map((item, index) => <TemplateItemRow key={item.key} item={item} number={index + 1} characters={characters}
                onChange={change => setItems(previous => previous.map(row => row.key === item.key ? { ...row, ...change } : row))}
                onRemove={() => setItems(previous => previous.filter(row => row.key !== item.key))} />)}
            {manual.map((item, index) => (
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} key={item.key}>
                    <TextField size='small' label={fillTemplate(text.manualCheck, { number: index + 1 })} value={item.text} required fullWidth slotProps={{ htmlInput: { maxLength: 160 } }}
                        onChange={e => setManual(previous => previous.map(row => row.key === item.key ? { ...row, text: e.target.value } : row))} />
                    <Button type='button' aria-label={fillTemplate(text.removeManual, { number: index + 1 })} onClick={() => setManual(previous => previous.filter(row => row.key !== item.key))}>{text.remove}</Button>
                </Stack>
            ))}
            <Stack direction='row' spacing={1} useFlexGap sx={{ flexWrap: 'wrap' }}>
                <Button type='button' variant='outlined' disabled={items.length >= 50 || runner.busy} onClick={() => setItems(previous => [...previous, emptyItem()])}>{text.addItem}</Button>
                <Button type='button' variant='outlined' disabled={manual.length >= 50 || runner.busy} onClick={() => setManual(previous => [...previous, { key: newKey(), text: '' }])}>{text.addManual}</Button>
                <Button type='submit' variant='contained' disabled={!valid || runner.busy}>{text.save}</Button>
            </Stack>
            {saved && <Typography role='status'>{text.saved}</Typography>}
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Stack>
    );
};

export const RaidPrepTemplateForm = ({ workspaceId, templates, characters }: { workspaceId: Guid; templates: readonly RaidPrepTemplate[]; characters: readonly CharacterOption[] }) => {
    const { template: text } = useTranslation(raidPrepText);
    const titleId = useId();
    const [selectedId, setSelectedId] = useState('');
    const selected = templates.find(template => template.id.toString() === selectedId);
    return (
        <Paper variant='outlined' component='section' aria-labelledby={titleId} sx={{ p: panelPadding }}>
            <Stack spacing={1.5}>
                <Typography component='h2' variant='h2' id={titleId}>{text.title}</Typography>
                <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
                <TextField select size='small' label={text.edit} value={selected ? selectedId : ''} onChange={e => setSelectedId(e.target.value)}>
                    <MenuItem value=''>{text.newTemplate}</MenuItem>
                    {templates.map(template => <MenuItem key={template.id.toString()} value={template.id.toString()}>{template.name}</MenuItem>)}
                </TextField>
                <TemplateEditor key={selected?.id.toString() ?? 'new'} workspaceId={workspaceId} template={selected} characters={characters} />
            </Stack>
        </Paper>
    );
};
