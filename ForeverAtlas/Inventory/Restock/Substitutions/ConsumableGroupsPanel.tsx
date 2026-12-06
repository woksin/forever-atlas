import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Stack, TextField, Typography } from '@mui/material';
import { Panel } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Farming/useCommandRunner';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { itemName, type ItemNames } from '../../ItemCatalog/Listing/ItemLabel';
import { ConsumableGroupsInWorkspace } from './Listing/Listing';
import { RemoveConsumableGroup } from './Removing/Removing';
import { SaveConsumableGroup } from './Saving/Saving';
import { substitutionsText } from './substitutionsText';

type Group = { id: Guid; name: string; itemIds: readonly number[] };

const GroupEditor = ({ workspaceId, group, close }: { workspaceId: Guid; group?: Group; close: () => void }) => {
    const text = useTranslation(substitutionsText);
    const [name, setName] = useState(group?.name ?? '');
    const [items, setItems] = useState(group?.itemIds.join(', ') ?? '');
    const [confirming, setConfirming] = useState(false);
    const [save, setSave] = SaveConsumableGroup.use();
    const [remove, setRemove] = RemoveConsumableGroup.use();
    const saving = useCommandRunner();
    const removing = useCommandRunner();
    const ids = items.split(',').map(item => item.trim());
    const itemIds = ids.map(Number);
    const valid = name.trim() && ids.length >= 2 && ids.length <= 12 && new Set(itemIds).size === ids.length &&
        ids.every((id, index) => /^\d{1,10}$/.test(id) && itemIds[index] > 0 && itemIds[index] <= 2147483647);
    const busy = saving.busy || removing.busy;
    const submit = async () => {
        if (await saving.run(() => {
            setSave({ workspaceId, groupId: group?.id ?? Guid.create(), name, itemIds });
            return save.execute();
        }, text.saveFailed)) close();
    };
    const deleteGroup = async () => {
        if (group && await removing.run(() => {
            setRemove({ workspaceId, groupId: group.id });
            return remove.execute();
        }, text.removeFailed)) close();
    };

    return <Stack spacing={1}>
        <TextField size='small' label={text.name} value={name} disabled={busy} slotProps={{ htmlInput: { maxLength: 80 } }}
            onChange={event => setName(event.target.value)} />
        <TextField size='small' label={text.itemIds} value={items} disabled={busy} helperText={text.itemIdsHint}
            slotProps={{ htmlInput: { maxLength: 154 } }} onChange={event => setItems(event.target.value)} />
        {confirming && <Alert severity='warning'>{text.removePrompt}</Alert>}
        {(saving.error || removing.error) && <Alert severity='error'>{saving.error || removing.error}</Alert>}
        <Stack direction='row' useFlexGap flexWrap='wrap' spacing={1}>
            {!confirming && <Button variant='contained' disabled={!valid || busy} onClick={submit}>{text.save}</Button>}
            {group && <Button color='error' disabled={busy} onClick={confirming ? deleteGroup : () => setConfirming(true)}>{text.remove}</Button>}
            <Button disabled={busy} onClick={confirming ? () => setConfirming(false) : close}>{text.cancel}</Button>
        </Stack>
    </Stack>;
};

export const ConsumableGroupsPanel = ({ workspaceId, names }: { workspaceId: Guid; names: ItemNames }) => {
    const text = useTranslation(substitutionsText);
    const format = useMessageFormat();
    const [isOpen, setOpen] = useState(false);
    const [editing, setEditing] = useState<Group | 'new'>();
    const [result] = ConsumableGroupsInWorkspace.when(isOpen).use(isOpen ? { workspaceId } : undefined);
    const groups = result.data?.[0]?.groups ?? [];
    return <Panel title={text.title} aside={<Button size='small' aria-expanded={isOpen} onClick={() => setOpen(open => !open)}>{text.management}</Button>}>
        <Typography variant='body2' color='text.secondary'>{text.intro}</Typography>
        {isOpen && <QueryState {...result}>
            <Stack spacing={1} alignItems='start'>
                <Button disabled={groups.length >= 30} onClick={() => setEditing('new')}>{text.add}</Button>
                {[...groups].sort((a, b) => a.name.localeCompare(b.name, format.locale)).map(group =>
                    <Stack key={group.id.toString()} spacing={0.5} alignItems='start'>
                        <Button size='small' onClick={() => setEditing(group)}>{format.fill(text.edit, { group: group.name })}</Button>
                        <Typography variant='body2'>{group.itemIds.map(id => `${itemName(id, names, text.unknown)} (#${id})`).join(', ')}</Typography>
                    </Stack>)}
                {editing && <GroupEditor key={editing === 'new' ? editing : editing.id.toString()} workspaceId={workspaceId}
                    group={editing === 'new' ? undefined : editing} close={() => setEditing(undefined)} />}
            </Stack>
        </QueryState>}
    </Panel>;
};
