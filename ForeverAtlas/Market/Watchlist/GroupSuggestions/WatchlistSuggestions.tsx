import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button } from '@cratis/components/Common';
import { QueryState } from '../../../Design/QueryState';
import { itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { WatchlistGroupSummary } from '../GroupOverview/GroupOverview';
import { groupsText } from '../Groups/groupsText';
import type { WatchlistEntry } from '../Listing/Listing';
import { WatchlistGroupSuggestionsInMarket } from './GroupSuggestions';
import '../Watchlist.css';

const pageSize = 20;

export const WatchlistSuggestions = ({ scope, group, watched, names, busy, onAdd }: {
    scope: { workspaceId: Guid; marketKey: string }; group: WatchlistGroupSummary; watched: WatchlistEntry[];
    names: ItemNames; busy: boolean; onAdd: (itemId: number) => Promise<boolean>;
}) => {
    const text = useTranslation(groupsText);
    const format = useMessageFormat();
    const [query] = WatchlistGroupSuggestionsInMarket.use(scope);
    const [limit, setLimit] = useState(pageSize);
    const members = new Set(watched.filter(item => item.organization?.groupIds.some(id => id.toString() === group.id.toString())).map(item => item.itemId));
    const suggestions = query.data.filter(row => !members.has(row.itemId));
    return <div className='watchlist-stack'>
        <h3 className='watchlist-subtitle'>{text.suggest}</h3>
        <p className='watchlist-hint'>{text.suggestHelp}</p>
        <QueryState {...query} hasData={query.hasData} isEmpty={suggestions.length === 0} emptyMessage={text.suggestEmpty}>
            <ul className='watchlist-list'>
                {suggestions.slice(0, limit).map(row => {
                    const name = itemName(row.itemId, names);
                    const reasons = [row.wanted && text.wanted, row.restock && text.restock, row.planInput && text.plan].filter(Boolean);
                    return <li key={row.itemId} className='watchlist-suggestion'>
                        <span className='watchlist-suggestion__text'>{name} · {reasons.join(' · ')}</span>
                        <Button variant='ghost' disabled={busy} onClick={() => void onAdd(row.itemId)} aria-label={format.fill(text.addLabel, { item: name, group: group.name })}>
                            {text.add}
                        </Button>
                    </li>;
                })}
            </ul>
            {suggestions.length > limit && <Button variant='ghost' onClick={() => setLimit(value => value + pageSize)}>{text.showMore}</Button>}
        </QueryState>
    </div>;
};
