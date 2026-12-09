import { useState, type ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory/Directory';
import { RestockProfilesInWorkspace } from '../../../Inventory/Restock/Listing/Listing';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { ApplyRestockBulkEdit } from '../../../Inventory/Restock/BulkEditing/BulkEditing';
import type { MarketOption } from '../../MarketOption';
import { AddWatchlistItem } from '../../Watchlist/Adding/Adding';
import { WatchlistGroupSummariesInMarket } from '../../Watchlist/GroupOverview/GroupOverview';
import { OrganizeWatchlistItem } from '../../Watchlist/OrganizingItem/OrganizingItem';
import { SetWantedItem } from '../../Watchlist/SettingWantedItem/SettingWantedItem';
import type { ShoppingListPreviewItem, ShoppingListPreviewList } from './Previewing';
import { ShoppingListRow, type Destination, type Choice } from './ShoppingListRow';
import { ShoppingListReviewViewModel } from './ShoppingListReviewViewModel';
import { shoppingListsText } from './shoppingListsText';
import '../ShoppingLists.css';

const ListSection = ({ name, count, defaultOpen, children }: { name: string; count: number; defaultOpen: boolean; children: ReactNode }) => {
    const [open, setOpen] = useState(defaultOpen);
    return <details className='shopping-lists__list' open={open} onToggle={event => setOpen(event.currentTarget.open)}>
        <summary><h3 className='shopping-lists__heading'>{name} · {count}</h3></summary>
        {children}
    </details>;
};

interface Props {
    workspaceId: Guid;
    markets: readonly MarketOption[];
    lists: readonly ShoppingListPreviewList[];
}

export const ShoppingListReview = withViewModel<ShoppingListReviewViewModel, Props>(ShoppingListReviewViewModel, ({ viewModel, props: { workspaceId, markets, lists } }) => {
    const text = useTranslation(shoppingListsText);
    const [ownerId, setOwner] = useState('');
    const [marketId, setMarket] = useState('');
    const [groupId, setGroup] = useState('');
    const [defaults, setDefaults] = useState<Record<number, Destination>>({});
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
    const [restock, setRestock] = ApplyRestockBulkEdit.use();
    const runner = viewModel.feedback;
    const targets = profiles.data.find(profile => profile.characterId.toString() === ownerId && profile.workspaceId.toString() === workspaceId.toString())?.items ?? [];
    const canRestock = !!owner && profiles.isSuccess && (profiles.hasData || !profiles.isPerforming) && targets.length < 100;
    const destinations: Record<Destination, string> = { skip: text.skip, wanted: text.wanted, watch: text.watch, restock: text.restock };

    const confirm = (key: string, item: ShoppingListPreviewItem, destination: Destination, quantity: number) =>
        viewModel.confirm(key, item, destination, quantity, {
            workspaceId, owner, market, group, groupPicked: !!groupId, canRestock, targets,
            commands: { wanted, setWanted, watch, setWatch, organize, setOrganization, restock, setRestock },
        }, text.saveFailed);

    const nothing = { value: '', label: text.none };
    return <div className='shopping-lists__stack'>
        <p className='shopping-lists__text'>{text.review}</p>
        <div className='shopping-lists__controls shopping-lists__controls--wide'>
            <LabeledDropdown label={text.character} value={ownerId} disabled={runner.busy} onChange={setOwner}
                options={[nothing, ...activeCharacters.map(character => ({ value: character.id.toString(), label: character.name }))]} />
            <LabeledDropdown label={text.market} value={marketId} disabled={runner.busy} onChange={value => { setMarket(value); setGroup(''); }}
                options={[nothing, ...markets.map(candidate => ({ value: candidate.key, label: candidate.label }))]} />
            <LabeledDropdown label={text.group} value={groupId} disabled={runner.busy || !market || !groups.isSuccess} onChange={setGroup}
                options={[nothing, ...groups.data.map(candidate => ({ value: candidate.id.toString(), label: candidate.name }))]} />
        </div>
        {!markets.length && <div role='alert'><Message severity='info' text={text.noMarket} live={false} /></div>}
        {characters.isSuccess && !characters.isPerforming && !activeCharacters.length && <div role='alert'><Message severity='info' text={text.noCharacter} live={false} /></div>}
        <div>
            {lists.map((list, index) => <ListSection key={index} name={list.name} count={list.items.length} defaultOpen={index === 0}>
                {!list.items.length ? <p className='shopping-lists__text'>{text.empty}</p> : <div className='shopping-lists__list-body'>
                    <LabeledDropdown label={text.listTarget} value={defaults[index] ?? 'skip'} disabled={runner.busy}
                        onChange={value => setDefaults(current => ({ ...current, [index]: value as Destination }))}
                        options={Object.entries(destinations).map(([value, label]) => ({ value, label }))} />
                    {list.items.map((item, itemIndex) => {
                        const key = `${index}:${itemIndex}`;
                        const choices: Choice = {
                            wanted: !!owner && item.observed,
                            watch: !!market && (!groupId || !!group),
                            restock: canRestock,
                        };
                        return <ShoppingListRow key={key} item={item} destinations={destinations} listDefault={defaults[index] ?? 'skip'}
                            choices={choices} existingRestock={targets.some(target => target.itemId === item.itemId)}
                            disabled={runner.busy} confirmed={viewModel.isConfirmed(key)} failed={viewModel.attempted === key && !!runner.errors.length}
                            onConfirm={(destination, quantity) => void confirm(key, item, destination, quantity)} />;
                    })}
                </div>}
            </ListSection>)}
        </div>
    </div>;
});
