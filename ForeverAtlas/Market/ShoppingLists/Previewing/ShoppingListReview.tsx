import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Accordion, AccordionDetails, AccordionSummary, Alert, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { RestockProfilesInWorkspace } from '../../../Inventory/Restock/Listing/Listing';
import { ApplyBulkEdit } from '../../../Workspaces/Changes/BulkEditing/BulkEditing';
import { BulkEditAction } from '../../../Workspaces/Changes/BulkEditing/BulkEditAction';
import type { MarketOption } from '../../MarketOption';
import { AddWatchlistItem } from '../../Watchlist/Adding/Adding';
import { WatchlistGroupSummariesInMarket } from '../../Watchlist/GroupOverview/GroupOverview';
import { OrganizeWatchlistItem } from '../../Watchlist/OrganizingItem/OrganizingItem';
import { SetWantedItem } from '../../Watchlist/SettingWantedItem/SettingWantedItem';
import type { ShoppingListPreviewItem, ShoppingListPreviewList } from './Previewing';
import { ShoppingListRow, type Destination, type Choice } from './ShoppingListRow';
import { shoppingListsText } from './shoppingListsText';

export const ShoppingListReview = ({ workspaceId, markets, lists }: {
    workspaceId: Guid;
    markets: readonly MarketOption[];
    lists: readonly ShoppingListPreviewList[];
}) => {
    const text = useTranslation(shoppingListsText);
    const [ownerId, setOwner] = useState('');
    const [marketId, setMarket] = useState('');
    const [groupId, setGroup] = useState('');
    const [defaults, setDefaults] = useState<Record<number, Destination>>({});
    const [confirmed, setConfirmed] = useState<ReadonlySet<string>>(new Set());
    const [characters] = CharactersInWorkspace.use({ workspaceId });
    const [profiles] = RestockProfilesInWorkspace.use({ workspaceId });
    const activeCharacters = characters.data.filter(character => character.retiredAt == null && character.workspaceId.toString() === workspaceId.toString());
    const owner = activeCharacters.find(character => character.id.toString() === ownerId);
    const market = markets.find(candidate => candidate.key === marketId);
    const [groups] = WatchlistGroupSummariesInMarket.when(!!market).use(market ? { workspaceId, marketKey: market.key } : undefined);
    const group = groups.data.find(candidate => candidate.id.toString() === groupId);
    const [wanted, setWanted] = SetWantedItem.use();
    const [watch, setWatch] = AddWatchlistItem.use();
    const [organize, setOrganization] = OrganizeWatchlistItem.use();
    const [restock, setRestock] = ApplyBulkEdit.use();
    const runner = useCommandRunner(text.saveFailed);
    const [attempted, setAttempted] = useState<string>();
    const targets = profiles.data.find(profile => profile.characterId.toString() === ownerId && profile.workspaceId.toString() === workspaceId.toString())?.items ?? [];
    const canRestock = !!owner && profiles.isSuccess && (profiles.hasData || !profiles.isPerforming) && targets.length < 100;
    const destinations: Record<Destination, string> = { skip: text.skip, wanted: text.wanted, watch: text.watch, restock: text.restock };

    const confirm = async (key: string, item: ShoppingListPreviewItem, destination: Destination, quantity: number) => {
        const { itemId } = item;
        if (itemId == null || runner.busy || confirmed.has(key)) return;
        setAttempted(key);
        const saved = await runner.run(async () => {
            if (destination === 'wanted' && owner && item.observed) {
                setWanted({ workspaceId, ownerId: owner.id, itemId, mustBeNew: true });
                return wanted.execute();
            }
            if (destination === 'watch' && market && (!groupId || group)) {
                const scope = { workspaceId, marketKey: market.key, itemId };
                if (group) {
                    setOrganization({ ...scope, organization: { groupIds: [group.id], tags: [] }, confirmSuggestion: true });
                    return organize.execute();
                }
                setWatch(scope);
                return watch.execute();
            }
            if (destination === 'restock' && owner && canRestock && targets.every(target => target.itemId !== itemId)) {
                const before = targets.map(target => ({ ...target, note: target.note ?? undefined }));
                const itemName = item.itemName && item.itemName.length <= 120 ? item.itemName : undefined;
                setRestock({ workspaceId, action: BulkEditAction.restock,
                    profiles: [{ characterId: owner.id, before, after: [...before, { itemId, itemName, targetQuantity: quantity }] }] });
                return restock.execute();
            }
            return { isSuccess: false };
        });
        if (saved) setConfirmed(previous => new Set(previous).add(key));
    };

    return <Stack spacing={2}>
        <Typography>{text.review}</Typography>
        <Stack direction={{ xs: 'column', md: 'row' }} spacing={1}>
            <TextField select fullWidth size='small' label={text.character} value={ownerId} disabled={runner.busy}
                onChange={event => setOwner(event.target.value)}>
                <MenuItem value=''>{text.none}</MenuItem>
                {activeCharacters.map(character =>
                    <MenuItem key={character.id.toString()} value={character.id.toString()}>{character.name}</MenuItem>)}
            </TextField>
            <TextField select fullWidth size='small' label={text.market} value={marketId} disabled={runner.busy}
                onChange={event => { setMarket(event.target.value); setGroup(''); }}>
                <MenuItem value=''>{text.none}</MenuItem>
                {markets.map(candidate => <MenuItem key={candidate.key} value={candidate.key}>{candidate.label}</MenuItem>)}
            </TextField>
            <TextField select fullWidth size='small' label={text.group} value={groupId} disabled={runner.busy || !market || !groups.isSuccess}
                onChange={event => setGroup(event.target.value)}>
                <MenuItem value=''>{text.none}</MenuItem>
                {groups.data.map(candidate => <MenuItem key={candidate.id.toString()} value={candidate.id.toString()}>{candidate.name}</MenuItem>)}
            </TextField>
        </Stack>
        {!markets.length && <Alert severity='info'>{text.noMarket}</Alert>}
        {characters.isSuccess && !characters.isPerforming && !activeCharacters.length && <Alert severity='info'>{text.noCharacter}</Alert>}
        <Stack>
            {lists.map((list, index) => <Accordion key={index} defaultExpanded={index === 0} disableGutters>
                <AccordionSummary><Typography component='h3'>{list.name} · {list.items.length}</Typography></AccordionSummary>
                <AccordionDetails>
                    {!list.items.length ? <Typography>{text.empty}</Typography> : <Stack spacing={1.5}>
                        <TextField select size='small' label={text.listTarget} value={defaults[index] ?? 'skip'} disabled={runner.busy}
                            onChange={event => setDefaults(current => ({ ...current, [index]: event.target.value as Destination }))}>
                            {Object.entries(destinations).map(([value, label]) => <MenuItem key={value} value={value}>{label}</MenuItem>)}
                        </TextField>
                        {list.items.map((item, itemIndex) => {
                            const key = `${index}:${itemIndex}`;
                            const choices: Choice = {
                                wanted: !!owner && item.observed,
                                watch: !!market && (!groupId || !!group),
                                restock: canRestock,
                            };
                            return <ShoppingListRow key={key} item={item} destinations={destinations} listDefault={defaults[index] ?? 'skip'}
                                choices={choices} existingRestock={targets.some(target => target.itemId === item.itemId)}
                                disabled={runner.busy} confirmed={confirmed.has(key)} failed={attempted === key && !!runner.errors.length}
                                onConfirm={(destination, quantity) => void confirm(key, item, destination, quantity)} />;
                        })}
                    </Stack>}
                </AccordionDetails>
            </Accordion>)}
        </Stack>
    </Stack>;
};
