import { useId, useState, type FormEvent } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { DialogButtons, DialogResult, useConfirmationDialog } from '@cratis/arc.react/dialogs';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { itemName, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { WatchlistGroupSummariesInMarket } from '../GroupOverview/GroupOverview';
import { WatchlistGroupEvidence } from '../GroupOverview/WatchlistGroupEvidence';
import { WatchlistSuggestions } from '../GroupSuggestions/WatchlistSuggestions';
import { WatchlistInMarket } from '../Listing/Listing';
import { OrganizeWatchlistItem } from '../OrganizingItem/OrganizingItem';
import { OrganizeWatchlistItemForm } from '../OrganizingItem/OrganizeWatchlistItemForm';
import { SetWatchlistGroup } from '../SettingGroup/SettingGroup';
import { groupsText } from './groupsText';

interface Scope { workspaceId: Guid; marketKey: string }

export const WatchlistGroupsPanel = (scope: Scope) => {
    const { workspaceId } = scope;
    const text = useTranslation(groupsText);
    const format = useMessageFormat();
    const title = useId();
    const names = useItemNames(workspaceId);
    const [summary] = WatchlistGroupSummariesInMarket.use(scope);
    const [watched] = WatchlistInMarket.use(scope);
    const [groupId, selectGroup] = useState('');
    const [itemId, selectItem] = useState('');
    const [draft, setDraft] = useState<string>();
    const [confirm] = useConfirmationDialog();
    const [awaitingDelete, setAwaitingDelete] = useState(false);
    const [setGroup, groupValues] = SetWatchlistGroup.use();
    const [organize, itemValues] = OrganizeWatchlistItem.use();
    const result = useCommandRunner(text.failed);
    const busy = result.busy || awaitingDelete;
    const group = summary.data.find(row => row.id.toString() === groupId);
    const item = watched.data.find(row => row.itemId.toString() === itemId);
    const name = draft ?? group?.name ?? '';
    const members = group ? watched.data.filter(row => row.organization?.groupIds.some(id => id.toString() === groupId)) : [];
    const canSave = !busy && !!name.trim() && name.trim() !== group?.name && (!!group || summary.data.length < 32);

    const saveGroup = async (event: FormEvent) => {
        event.preventDefault();
        if (!canSave) return;
        const id = group?.id ?? Guid.parse(crypto.randomUUID());
        if (await result.run(() => {
            groupValues({ workspaceId, groupId: id, name: name.trim() });
            return setGroup.execute();
        })) {
            selectGroup(id.toString());
            setDraft(undefined);
        }
    };

    const deleteGroup = async () => {
        if (!group || busy) return;
        setAwaitingDelete(true);
        try {
            if (await confirm(text.remove, format.fill(text.deleteQuestion, { name: group.name }), DialogButtons.YesNo) !== DialogResult.Yes) return;
            if (await result.run(() => {
                groupValues({ workspaceId, groupId: group.id, name: undefined });
                return setGroup.execute();
            })) {
                selectGroup('');
                setDraft(undefined);
            }
        } finally {
            setAwaitingDelete(false);
        }
    };

    const organizeItem = (id: number, groupIds: Guid[], tags: string[], confirmSuggestion: boolean) => result.run(() => {
        itemValues({ ...scope, itemId: id, organization: { groupIds, tags }, confirmSuggestion });
        return organize.execute();
    });

    return <Paper variant='outlined' component='section' aria-labelledby={title} sx={{ p: 2 }}>
        <Stack spacing={2}>
            <Typography id={title} variant='h6' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.explanation}</Typography>
            {!!result.errors.length && <Alert severity='error'>{text.failed}</Alert>}
            {result.succeeded && <Alert severity='success'>{text.saved}</Alert>}
            <QueryState {...summary}>
                <Stack component='form' spacing={1} onSubmit={saveGroup} direction={{ xs: 'column', md: 'row' }}>
                    <TextField select size='small' label={text.chooseGroup} value={group?.id.toString() ?? ''} disabled={busy}
                        onChange={event => { selectGroup(event.target.value); setDraft(undefined); }} sx={{ minWidth: 200 }}>
                        <MenuItem value=''>{text.create}</MenuItem>
                        {summary.data.map(row => <MenuItem key={row.id.toString()} value={row.id.toString()}>{row.name}</MenuItem>)}
                    </TextField>
                    <TextField size='small' label={text.groupName} value={name} disabled={busy}
                        onChange={event => setDraft(event.target.value)} helperText={text.groupLimits} slotProps={{ htmlInput: { maxLength: 48 } }} />
                    <Button type='submit' disabled={!canSave}>{group ? text.rename : text.create}</Button>
                    {group && <Button onClick={() => void deleteGroup()} disabled={busy} color='error'>{text.remove}</Button>}
                </Stack>
                {group && <WatchlistGroupEvidence group={group} />}
                <QueryState {...watched}>
                    {group && members.length > 0 && <TextField select size='small' label={format.fill(text.members, { group: group.name })}
                        value={members.some(row => row.itemId.toString() === itemId) ? itemId : ''} disabled={busy}
                        onChange={event => selectItem(event.target.value)}>
                        <MenuItem value='' disabled>{text.watchedItem}</MenuItem>
                        {members.map(row => <MenuItem key={row.itemId} value={row.itemId.toString()}>
                            {[itemName(row.itemId, names), ...(row.organization?.tags ?? [])].join(' · ')}
                        </MenuItem>)}
                    </TextField>}
                    {watched.data.length > 0 && <Stack spacing={1}>
                        <Typography component='h3' variant='subtitle1'>{text.organize}</Typography>
                        <TextField select size='small' label={text.watchedItem} value={item?.itemId.toString() ?? ''} disabled={busy}
                            onChange={event => selectItem(event.target.value)}>
                            <MenuItem value='' disabled>{text.watchedItem}</MenuItem>
                            {watched.data.map(row => <MenuItem key={row.itemId} value={row.itemId.toString()}>{itemName(row.itemId, names)}</MenuItem>)}
                        </TextField>
                        {item && <OrganizeWatchlistItemForm key={`${item.itemId}:${JSON.stringify(item.organization)}`} item={item}
                            groups={summary.data} busy={busy} onSave={(ids, tags) => organizeItem(item.itemId, ids, tags, false)} />}
                    </Stack>}
                    {group && <WatchlistSuggestions key={group.id.toString()} scope={scope} group={group} watched={watched.data} names={names}
                        busy={busy} onAdd={id => organizeItem(id, [group.id], [], true)} />}
                </QueryState>
            </QueryState>
        </Stack>
    </Paper>;
};
