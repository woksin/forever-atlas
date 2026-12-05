// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Box, Checkbox, FormControlLabel, Paper, Tab, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TableSortLabel, Tabs, TextField, Typography } from '@mui/material';
import { ItemPrice, PricesInMarket } from './Current';
import { AlertChip } from './AlertChip';
import { ScreenerView } from './ScreenerView';
import { QueryState } from '../../../Design/QueryState';
import type { Guid } from '@cratis/fundamentals';
import { isItemIdLabel, ItemLabel, itemName, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { Freshness } from '../../Freshness';
import { ConfidenceChip, FreshnessChip } from '../../MarketChips';
import { WatchedItem } from '../../WatchedItem';
import { categoryLabel, formatPercent, formatPrice, formatQuantity, freshnessOf } from '../../marketFormat';

export interface MarketScreenerProps {
    marketKey: string;
    watchlist: WatchedItem[];
    itemWorkspaceId?: Guid;
    /** Renders the watch control of one row. The screener does not know how watching works. */
    renderWatch?: (itemId: number, itemName: string) => ReactNode;
}

type SortKey = 'itemName' | 'askCopper' | 'referenceCopper' | 'depthNearAskQuantity' | 'listings' | 'spreadCopper' | 'change24hPercent' | 'change7dPercent' | 'volatilityPercent' | 'observedAt';

interface Column {
    key: SortKey;
    label: string;
    hint: string;
    numeric: boolean;
}

const columns: Column[] = [
    { key: 'itemName', label: 'Item', hint: 'Item name', numeric: false },
    { key: 'askCopper', label: 'Ask', hint: 'Lowest unit price listed at the latest observation', numeric: true },
    { key: 'referenceCopper', label: 'Reference', hint: 'Median of the snapshot medians over the last 7 days; needs at least 3 priced snapshots', numeric: true },
    { key: 'depthNearAskQuantity', label: 'Near ask', hint: 'Units listed within 5% above the ask, when the source reported the book', numeric: true },
    { key: 'listings', label: 'Listings', hint: 'Auctions listed at the latest observation', numeric: true },
    { key: 'spreadCopper', label: 'Spread', hint: 'Latest snapshot median minus the ask', numeric: true },
    { key: 'change24hPercent', label: '24h', hint: 'Change of the snapshot median against the observation nearest 24 hours earlier (within 6 hours)', numeric: true },
    { key: 'change7dPercent', label: '7d', hint: 'Change of the snapshot median against the observation nearest 7 days earlier (within 24 hours)', numeric: true },
    { key: 'volatilityPercent', label: 'Volatility', hint: 'Robust spread of snapshot-to-snapshot returns over 7 days (scaled median absolute deviation)', numeric: true },
    { key: 'observedAt', label: 'Age', hint: 'When the source observed this price', numeric: false },
];

const views: { view: ScreenerView; label: string }[] = [
    { view: ScreenerView.All, label: 'All' },
    { view: ScreenerView.Watchlist, label: 'Watchlist' },
    { view: ScreenerView.Materials, label: 'Materials' },
    { view: ScreenerView.Consumables, label: 'Consumables' },
    { view: ScreenerView.Gear, label: 'Gear' },
    { view: ScreenerView.Recipes, label: 'Recipes' },
];

const sortValue = (price: ItemPrice, key: SortKey): number | string | undefined => {
    const value = price[key];
    return value instanceof Date ? value.getTime() : value ?? undefined;
};

/** Sorts with unknown values last in either direction: a missing price is not a low price. */
const compare = (a: ItemPrice, b: ItemPrice, key: SortKey, descending: boolean): number => {
    const left = sortValue(a, key);
    const right = sortValue(b, key);
    if (left === undefined && right === undefined) return a.itemName.localeCompare(b.itemName);
    if (left === undefined) return 1;
    if (right === undefined) return -1;
    const order = typeof left === 'string' ? left.localeCompare(String(right)) : left - Number(right);
    return descending ? -order : order;
};

const ChangeCell = ({ percent }: { percent?: number }) => (
    <TableCell align='right' sx={{ color: percent == null || percent === 0 ? 'text.secondary' : percent > 0 ? 'success.main' : 'error.main', fontVariantNumeric: 'tabular-nums' }}>
        {formatPercent(percent)}
    </TableCell>
);

/** Live price screener of one market scope. Values the source did not report are shown as a dash, never as zero. */
export const MarketScreener = ({ marketKey, watchlist, renderWatch, itemWorkspaceId }: MarketScreenerProps) => {
    const navigate = useNavigate();
    const [params] = useSearchParams();
    const [result] = PricesInMarket.when(!!marketKey).use({ marketKey });
    const names = useItemNames(itemWorkspaceId);
    const [view, setView] = useState(ScreenerView.All);
    const [search, setSearch] = useState('');
    const [onlyListed, setOnlyListed] = useState(false);
    const [hideStale, setHideStale] = useState(false);
    const [sortKey, setSortKey] = useState<SortKey>('itemName');
    const [descending, setDescending] = useState(false);

    const watched = useMemo(() => new Map(watchlist.map(item => [item.itemId, item])), [watchlist]);

    const rows = useMemo(() => {
        const text = search.trim().toLowerCase();
        return result.data
            .map(price => !price.isFixture && isItemIdLabel(price.itemId, price.itemName)
                ? { price, name: itemName(price.itemId, names, price.itemName) }
                : { price, name: price.itemName })
            .filter(({ price }) => view === ScreenerView.All || (view === ScreenerView.Watchlist ? watched.has(price.itemId) : price.category === view))
            .filter(({ price, name }) => !text || name.toLowerCase().includes(text) || price.itemId.toString() === text)
            .filter(({ price }) => !onlyListed || price.askCopper != null)
            .filter(({ price }) => !hideStale || freshnessOf(price.observedAt) !== Freshness.Stale)
            .sort((a, b) => sortKey === 'itemName'
                ? a.name.localeCompare(b.name) * (descending ? -1 : 1)
                : compare(a.price, b.price, sortKey, descending));
    }, [result.data, view, search, onlyListed, hideStale, sortKey, descending, watched, names]);

    const sortBy = (key: SortKey) => {
        if (key === sortKey) setDescending(!descending);
        else { setSortKey(key); setDescending(key !== 'itemName'); }
    };

    const open = (itemId: number) => {
        const next = new URLSearchParams(params);
        next.set('market', marketKey);
        navigate(`/market/items/${itemId}?${next.toString()}`);
    };

    const emptyMessage = view === ScreenerView.Watchlist && watchlist.length === 0
        ? 'Nothing is watched in this market yet. Use the Watch control on a row to add an item.'
        : 'No item matches this view and filter.';

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Tabs value={view} onChange={(_, next: ScreenerView) => setView(next)} variant='scrollable' aria-label='Screener views'>
                {views.map(entry => <Tab key={entry.view} value={entry.view} label={entry.view === ScreenerView.Watchlist ? `${entry.label} (${watchlist.length})` : entry.label} />)}
            </Tabs>
            <Box sx={{ display: 'flex', gap: 2, alignItems: 'center', flexWrap: 'wrap' }}>
                <TextField size='small' label='Search by name or item id' value={search} onChange={event => setSearch(event.target.value)} sx={{ minWidth: 260 }} />
                <FormControlLabel control={<Checkbox checked={onlyListed} onChange={event => setOnlyListed(event.target.checked)} />} label='Only items with an ask' />
                <FormControlLabel control={<Checkbox checked={hideStale} onChange={event => setHideStale(event.target.checked)} />} label='Hide stale' />
                <Typography variant='body2' color='text.secondary' aria-live='polite'>{rows.length} of {result.data.length} items</Typography>
            </Box>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage='No prices were observed in this market yet.'>
                {rows.length === 0 ? <Typography color='text.secondary'>{emptyMessage}</Typography> : (
                    <TableContainer component={Paper} variant='outlined'>
                        <Table size='small' aria-label='Market prices'>
                            <TableHead>
                                <TableRow>
                                    {columns.map(column => (
                                        <TableCell key={column.key} align={column.numeric ? 'right' : 'left'} sortDirection={sortKey === column.key ? (descending ? 'desc' : 'asc') : false} title={column.hint}>
                                            <TableSortLabel active={sortKey === column.key} direction={sortKey === column.key && descending ? 'desc' : 'asc'} onClick={() => sortBy(column.key)}>
                                                {column.label}
                                            </TableSortLabel>
                                        </TableCell>
                                    ))}
                                    <TableCell>Confidence</TableCell>
                                    <TableCell>Source</TableCell>
                                    {renderWatch && <TableCell>Watch</TableCell>}
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {rows.map(({ price, name }) => (
                                    <TableRow key={price.itemId} hover tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => open(price.itemId)} onKeyDown={event => { if (event.key === 'Enter' && event.target === event.currentTarget) open(price.itemId); }}>
                                        <TableCell>
                                            <Typography variant='body2'>{!price.isFixture && isItemIdLabel(price.itemId, price.itemName)
                                                ? <ItemLabel itemId={price.itemId} names={names} fallback={price.itemName} />
                                                : price.itemName}</Typography>
                                            <Typography variant='caption' color='text.secondary'>{categoryLabel(price.category)} · #{price.itemId}</Typography>
                                            {' '}<AlertChip askCopper={price.askCopper} watched={watched.get(price.itemId)} />
                                        </TableCell>
                                        <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{price.askCopper == null ? <Typography variant='body2' color='text.secondary'>None listed</Typography> : formatPrice(price.askCopper)}</TableCell>
                                        <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatPrice(price.referenceCopper)}</TableCell>
                                        <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatQuantity(price.depthNearAskQuantity)}</TableCell>
                                        <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatQuantity(price.listings)}</TableCell>
                                        <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatPrice(price.spreadCopper)}</TableCell>
                                        <ChangeCell percent={price.change24hPercent} />
                                        <ChangeCell percent={price.change7dPercent} />
                                        <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{price.volatilityPercent == null ? '—' : `${price.volatilityPercent.toFixed(1)}%`}</TableCell>
                                        <TableCell><FreshnessChip observedAt={price.observedAt} factType={price.factType} /></TableCell>
                                        <TableCell><ConfidenceChip confidence={price.confidence} /></TableCell>
                                        <TableCell><Typography variant='body2' color={price.isFixture ? 'warning.main' : 'text.secondary'}>{price.isFixture ? `${price.providerId} (fixture)` : price.providerId}</Typography></TableCell>
                                        {renderWatch && <TableCell onClick={event => event.stopPropagation()}>{renderWatch(price.itemId, name)}</TableCell>}
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    </TableContainer>
                )}
            </QueryState>
        </Box>
    );
};
