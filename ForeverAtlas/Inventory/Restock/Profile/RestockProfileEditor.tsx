// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Autocomplete, Box, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { CharacterRole } from '../../../Characters/Roster/Roles/CharacterRole';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import type { CharacterNames } from '../../../Farming/useCharacterNames';
import { type ItemNames, itemName } from '../../ItemCatalog/Listing/ItemLabel';
import { RestockProfilesInWorkspace, type RestockProfile } from '../Listing/Listing';
import { SaveRestockProfile } from './Profile';
import { inventoryText } from '../../inventoryText';
import { ClassSupplySuggestions } from '../ClassSupplies/ClassSupplySuggestions';
import { useMessageFormat } from '../../../Localization/useMessageFormat';

export interface RestockItemOption {
    itemId: number;
    name?: string | null;
}

interface Draft {
    key: string;
    itemId: string;
    itemName: string;
    quantity: string;
    note: string;
}

const maxRows = 100;
const newKey = () => Guid.create().toString();
const positiveInteger = (input: string, max: number) => /^\d+$/.test(input) && Number(input) > 0 && Number(input) <= max;

const draftsOf = (profile: RestockProfile | undefined): Draft[] => profile?.items.map(line => ({
    key: newKey(), itemId: String(line.itemId), itemName: line.itemName, quantity: String(line.targetQuantity), note: line.note ?? '',
})) ?? [];

const DraftRow = ({ draft, number, onChange, onRemove }: { draft: Draft; number: number; onChange: (change: Partial<Draft>) => void; onRemove: () => void }) => {
    const { profile: text } = useTranslation(inventoryText);
    const format = useMessageFormat();
    return (
    <Box component='fieldset' sx={{ m: 0, p: 1.5, border: 1, borderColor: 'divider', borderRadius: 1, minWidth: 0 }}>
        <Typography component='legend' variant='subtitle2'>{format.fill(text.target, { number })}</Typography>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'flex-start' }}>
            <TextField size='small' label={text.itemId} value={draft.itemId} required onChange={event => onChange({ itemId: event.target.value })}
                error={!!draft.itemId && !positiveInteger(draft.itemId, 2_147_483_647)} slotProps={{ htmlInput: { inputMode: 'numeric' } }} sx={{ width: { xs: '100%', sm: 130 } }} />
            <TextField size='small' label={text.displayName} value={draft.itemName} onChange={event => onChange({ itemName: event.target.value })}
                helperText={text.displayNameHelp} slotProps={{ htmlInput: { maxLength: 120 } }} sx={{ flex: '1 1 200px' }} />
            <TextField size='small' label={text.targetQuantity} value={draft.quantity} required onChange={event => onChange({ quantity: event.target.value })}
                error={!!draft.quantity && !positiveInteger(draft.quantity, 1_000_000)} slotProps={{ htmlInput: { inputMode: 'numeric' } }} sx={{ width: { xs: '100%', sm: 150 } }} />
            <TextField size='small' label={text.note} value={draft.note} onChange={event => onChange({ note: event.target.value })}
                slotProps={{ htmlInput: { maxLength: 160 } }} sx={{ flex: '1 1 200px' }} />
            <Button type='button' onClick={onRemove} aria-label={format.fill(text.removeAria, { number })}>{text.remove}</Button>
        </Stack>
    </Box>
    );
};

const Editor = ({ workspaceId, characterId, characters, profile, options, names }: {
    workspaceId: Guid; characterId: string; characters: CharacterNames; profile?: RestockProfile; options: readonly RestockItemOption[]; names: ItemNames;
}) => {
    const { profile: text, common } = useTranslation(inventoryText);
    const format = useMessageFormat();
    const [command, setValues] = SaveRestockProfile.use();
    const { busy, succeeded, errors, run } = useCommandRunner(text.saveFailed);
    const [drafts, setDrafts] = useState<Draft[]>(() => draftsOf(profile));
    const [alsoFor, setAlsoFor] = useState<string[]>([]);
    const [picked, setPicked] = useState<RestockItemOption | null>(null);

    const ids = drafts.map(draft => draft.itemId);
    const hasDuplicates = new Set(ids).size !== ids.length;
    const valid = !hasDuplicates && drafts.every(draft => positiveInteger(draft.itemId, 2_147_483_647) && positiveInteger(draft.quantity, 1_000_000));
    const nameOf = (option: RestockItemOption) => itemName(option.itemId, names, option.name ?? undefined);
    const label = (option: RestockItemOption) => `${nameOf(option)} (${option.itemId})`;

    const add = (option?: RestockItemOption, quantity = 1) => setDrafts(previous => [...previous, {
        key: newKey(), itemId: option ? String(option.itemId) : '', itemName: option ? nameOf(option) : '', quantity: String(quantity), note: '',
    }]);

    const save = () => run(() => {
        setValues({
            workspaceId,
            characterIds: [characterId, ...alsoFor].map(id => Guid.parse(id)),
            items: drafts.map(draft => ({ itemId: Number(draft.itemId), itemName: draft.itemName, targetQuantity: Number(draft.quantity), note: draft.note })),
        });
        return command.execute();
    });

    return (
        <Stack spacing={1.5}>
            {drafts.map((draft, index) => <DraftRow key={draft.key} draft={draft} number={index + 1}
                onChange={change => setDrafts(previous => previous.map(row => row.key === draft.key ? { ...row, ...change } : row))}
                onRemove={() => setDrafts(previous => previous.filter(row => row.key !== draft.key))} />)}
            {drafts.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noTargets}</Typography>}
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} useFlexGap sx={{ flexWrap: 'wrap', alignItems: 'flex-start' }}>
                <Autocomplete size='small' options={options.filter(option => !ids.includes(String(option.itemId)))} value={picked} getOptionLabel={label}
                    isOptionEqualToValue={(option, value) => option.itemId === value.itemId} disabled={busy || drafts.length >= maxRows}
                    onChange={(_, option) => { if (option) { add(option); } setPicked(null); }} sx={{ flex: '1 1 320px' }}
                    renderInput={params => <TextField {...params} label={text.addObserved} helperText={text.addObservedHelp} />} />
                <Button type='button' variant='outlined' disabled={busy || drafts.length >= maxRows} onClick={() => add()}>{text.addById}</Button>
            </Stack>
            <ClassSupplySuggestions workspaceId={workspaceId} characterId={characterId} selectedIds={ids} disabled={busy || drafts.length >= maxRows}
                onAdd={(itemId, name, quantity) => add({ itemId, name }, quantity)} />
            <TextField select size='small' label={text.alsoApply} value={alsoFor} disabled={busy}
                onChange={event => setAlsoFor(typeof event.target.value === 'string' ? event.target.value.split(',') : event.target.value as unknown as string[])}
                helperText={text.alsoApplyHelp} slotProps={{ select: { multiple: true } }} sx={{ maxWidth: 420 }}>
                {characters.options.filter(option => option.id !== characterId).map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            {hasDuplicates && <Alert severity='warning' variant='outlined'>{text.duplicate}</Alert>}
            <Box><Button variant='contained' onClick={save} disabled={busy || !valid}>{busy ? common.saving : alsoFor.length > 0 ? format.fill(text.saveFor, { count: alsoFor.length + 1 }) : text.save}</Button></Box>
            {succeeded && <Alert severity='success'>{text.recorded}</Alert>}
            {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        </Stack>
    );
};

/** Edits the restock targets of one character and can apply the same list to others. */
export const RestockProfileEditor = ({ workspaceId, characters, options, names, initialCharacterId }: {
    workspaceId: Guid; characters: CharacterNames; options: readonly RestockItemOption[]; names: ItemNames; initialCharacterId?: string;
}) => {
    const { profile: text } = useTranslation(inventoryText);
    const [result] = RestockProfilesInWorkspace.use({ workspaceId });
    const [chosen, setChosen] = useState<string>();
    const [defaultCharacterId, setDefaultCharacterId] = useState<string>();
    const first = characters.options[0];
    if (!first) return null;
    // Pin the automatic choice when the roster arrives. A role change alone must not reset the draft.
    if (!characters.options.some(option => option.id === defaultCharacterId)) {
        setDefaultCharacterId(characters.options.find(option => option.roles?.includes(CharacterRole.banker))?.id ?? first.id);
    }
    const characterId = chosen ?? initialCharacterId ?? defaultCharacterId ?? first.id;
    const profile = result.data.find(candidate => candidate.workspaceId.toString() === workspaceId.toString() &&
        candidate.characterId.toString() === characterId);
    // The editor starts again from the stored targets when the character changes or its profile is stored.
    const revision = profile?.items.map(line => `${line.itemId}:${line.targetQuantity}:${line.itemName}:${line.note ?? ''}`).join('|') ?? '';

    return (
        <Panel title={text.title}>
            <TextField select size='small' label={text.character} value={characterId} onChange={event => setChosen(event.target.value)} sx={{ maxWidth: 280 }}>
                {characters.options.map(option => <MenuItem key={option.id} value={option.id}>{option.name}</MenuItem>)}
            </TextField>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                <Editor key={`${characterId}:${revision}`} workspaceId={workspaceId} characterId={characterId} characters={characters} profile={profile} options={options} names={names} />
            </QueryState>
        </Panel>
    );
};
