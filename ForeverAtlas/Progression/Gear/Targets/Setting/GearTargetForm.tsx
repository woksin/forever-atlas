// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Autocomplete, Button, MenuItem, Stack, TextField, createFilterOptions } from '@mui/material';
import { useCommandRunner } from '../../../../Design/useCommandRunner';
import { ItemNames } from '../../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../../Localization/useMessageFormat';
import { gearTargetText } from '../gearTargetText';
import { SetGearTarget } from './Setting';

interface ItemOption { id: number; name: string }

const filterItems = createFilterOptions<ItemOption>({ limit: 50, stringify: option => `${option.name} ${option.id}` });

export const GearTargetForm = ({ workspaceId, characterId, names }: { workspaceId: Guid; characterId: Guid; names: ItemNames }) => {
    const text = useTranslation(gearTargetText);
    const { fill } = useMessageFormat();
    const [slot, setSlot] = useState(1);
    const [input, setInput] = useState('');
    const [command] = SetGearTarget.use();
    const runner = useCommandRunner(text.saveFailed);
    const options = useMemo(() => [...names].map(([id, item]) => ({ id, name: item.name }))
        .sort((a, b) => a.name.localeCompare(b.name) || a.id - b.id), [names]);
    const optionLabel = (option: ItemOption) => fill(text.itemOption, { name: option.name, id: option.id });
    const itemId = /^\d+$/.test(input.trim()) ? Number(input) : 0;
    const canSave = !runner.busy && itemId > 0 && itemId <= 2_147_483_647;

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!canSave) return;
        const saved = await runner.run(() => {
            command.workspaceId = workspaceId;
            command.characterId = characterId;
            command.slot = slot;
            command.itemId = itemId;
            return command.execute();
        });
        if (saved) setInput('');
    };

    return <Stack component='form' spacing={1} onSubmit={save}>
        {!!runner.errors.length && <Alert severity='error'>{text.saveFailed}</Alert>}
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
            <TextField select size='small' label={text.slot} value={slot} disabled={runner.busy}
                onChange={event => setSlot(Number(event.target.value))} sx={{ minWidth: 160 }}>
                {Object.entries(text.slots).map(([id, label]) => <MenuItem key={id} value={Number(id)}>{label}</MenuItem>)}
            </TextField>
            <Autocomplete freeSolo size='small' options={options} value={null} inputValue={input} filterOptions={filterItems}
                getOptionLabel={option => typeof option === 'string' ? option : optionLabel(option)} getOptionKey={option => typeof option === 'string' ? option : option.id}
                onInputChange={(_, value, reason) => { if (reason === 'input' || reason === 'clear') setInput(value); }}
                onChange={(_, value) => setInput(typeof value === 'string' ? value : value?.id.toString() ?? '')}
                disabled={runner.busy} sx={{ flex: 1 }}
                renderInput={params => <TextField {...params} label={text.item} helperText={names.get(itemId)?.name ?? text.idHint} />} />
            <Button type='submit' variant='contained' disabled={!canSave} sx={{ alignSelf: { sm: 'start' } }}>{text.add}</Button>
        </Stack>
    </Stack>;
};
