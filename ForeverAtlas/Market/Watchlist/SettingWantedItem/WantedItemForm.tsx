// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, MenuItem, Stack, TextField } from '@mui/material';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ItemPasteInput, type ItemPasteValue } from '../../../Inventory/ItemCatalog/Resolving/ItemPasteInput';
import { parsePrice } from '../../marketFormat';
import { WantedItem } from '../ListingWantedItems/ListingWantedItems';
import { wantedText } from '../wantedText';
import { SetWantedItem } from './SettingWantedItem';

interface WantedItemFormProps {
    workspaceId: Guid;
    names: ItemNames;
    editing?: WantedItem;
    onFinish: () => void;
    onCancel: () => void;
}

export const WantedItemForm = ({ workspaceId, names, editing, onFinish, onCancel }: WantedItemFormProps) => {
    const text = useTranslation(wantedText);
    const [roster] = CharactersInWorkspace.use({ workspaceId });
    const [command] = SetWantedItem.use();
    const [ownerId, setOwnerId] = useState(editing?.ownerId.toString() ?? '');
    const [draftItem, setDraftItem] = useState<ItemPasteValue>({ text: '' });
    const [target, setTarget] = useState(editing?.targetCopper?.toString() ?? '');
    const [note, setNote] = useState(editing?.note ?? '');
    const runner = useCommandRunner(text.saveFailed);
    const { busy } = runner;

    const owners = roster.data.filter(character => character.retiredAt == null && character.workspaceId.toString() === workspaceId.toString());
    const owner = owners.find(character => character.id.toString() === ownerId);
    const observedName = editing && names.get(editing.itemId)?.name;
    const item = editing ? { text: String(editing.itemId), item: observedName ? { itemId: editing.itemId, name: observedName } : undefined } : draftItem;
    const itemId = item.item?.itemId;
    const targetCopper = parsePrice(target);
    const invalidTarget = !!target.trim() && !validTarget(targetCopper ?? 0);
    const canSave = itemId !== undefined && !invalidTarget && !busy;
    const identityLocked = busy || editing != null;

    const save = async (event: FormEvent) => {
        event.preventDefault();
        if (!canSave || !owner || itemId === undefined) return;
        const saved = await runner.run(() => {
            command.workspaceId = workspaceId;
            command.ownerId = owner.id;
            command.itemId = itemId;
            command.targetCopper = targetCopper;
            command.note = note.trim() || undefined;
            return command.execute();
        });
        if (saved) onFinish();
    };

    return <QueryState isPerforming={roster.isPerforming} hasData={roster.hasData} isAuthorized={roster.isAuthorized} isSuccess={roster.isSuccess}>
        <Stack component='form' spacing={2} onSubmit={save}>
            {!!runner.errors.length && <Alert severity='error'>{text.saveFailed}</Alert>}
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
                <TextField select required size='small' fullWidth label={text.owner} value={owner?.id.toString() ?? ''} disabled={identityLocked}
                    onChange={event => setOwnerId(event.target.value)}>
                    {owners.map(character => <MenuItem key={character.id.toString()} value={character.id.toString()}>{character.name}</MenuItem>)}
                </TextField>
                <ItemPasteInput workspaceId={workspaceId} value={item} onChange={setDraftItem} disabled={identityLocked} />
                <TextField size='small' fullWidth label={text.target} value={target} error={invalidTarget} helperText={text.targetHint}
                    disabled={busy} onChange={event => setTarget(event.target.value)} />
            </Stack>
            <TextField size='small' label={text.note} value={note} disabled={busy} onChange={event => setNote(event.target.value)}
                slotProps={{ htmlInput: { maxLength: 160 } }} />
            <Stack direction='row' spacing={1}>
                <Button type='submit' variant='contained' disabled={!canSave || !owner}>{text.add}</Button>
                {editing && <Button onClick={onCancel} disabled={busy}>{text.cancel}</Button>}
            </Stack>
        </Stack>
    </QueryState>;
};

const validTarget = (copper: number) => copper > 0 && Number.isSafeInteger(copper);
