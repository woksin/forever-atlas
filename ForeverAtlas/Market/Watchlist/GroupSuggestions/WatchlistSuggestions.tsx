import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Button, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import type { WatchlistGroupSummary } from '../GroupOverview/GroupOverview';
import { groupsText } from '../Groups/groupsText';
import type { WatchlistEntry } from '../Listing/Listing';
import { WatchlistGroupSuggestionsInMarket } from './GroupSuggestions';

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
    return <Stack spacing={1}>
        <Typography component='h3' variant='subtitle1'>{text.suggest}</Typography>
        <Typography variant='body2' color='text.secondary'>{text.suggestHelp}</Typography>
        <QueryState {...query} isEmpty={suggestions.length === 0} emptyMessage={text.suggestEmpty}>
            <Stack component='ul' spacing={1} sx={{ listStyle: 'none', p: 0, m: 0 }}>
                {suggestions.slice(0, limit).map(row => {
                    const name = itemName(row.itemId, names);
                    const reasons = [row.wanted && text.wanted, row.restock && text.restock, row.planInput && text.plan].filter(Boolean);
                    return <Stack component='li' key={row.itemId} direction='row' alignItems='center' justifyContent='space-between' spacing={1}>
                        <Typography variant='body2'>{name} · {reasons.join(' · ')}</Typography>
                        <Button disabled={busy} onClick={() => void onAdd(row.itemId)} aria-label={format.fill(text.addLabel, { item: name, group: group.name })}>
                            {text.add}
                        </Button>
                    </Stack>;
                })}
            </Stack>
            {suggestions.length > limit && <Button onClick={() => setLimit(value => value + pageSize)}>{text.showMore}</Button>}
        </QueryState>
    </Stack>;
};
