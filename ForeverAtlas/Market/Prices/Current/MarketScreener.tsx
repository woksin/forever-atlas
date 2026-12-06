// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { ReactNode, useMemo, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Box, Checkbox, FormControlLabel, Paper, Tab, TableBody, TableCell, TableContainer, TableHead, TableRow, TableSortLabel, Tabs, TextField, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { ScreenerPrice, ScreenerPricesInWorkspace } from './Screener';
import { ReferencePrice } from './ReferencePrice';
import { AlertChip } from './AlertChip';
import { ScreenerView } from './ScreenerView';
import { QueryState } from '../../../Design/QueryState';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import type { Guid } from '@cratis/fundamentals';
import { isItemIdLabel, ItemLabel, itemName, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { Freshness } from '../../Freshness';
import { ConfidenceChip, FreshnessChip } from '../../MarketChips';
import { WatchedItem } from '../../WatchedItem';
import { freshnessOf } from '../../marketFormat';
import { usePricesLabels } from '../usePricesLabels';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import { SaveCurrentView } from '../../../Layout/SavedViews/SaveCurrentView';
import { TableId } from '../../../Layout/TablePreferences/TableId';
import { TablePreferenceControls } from '../../../Layout/TablePreferences/TablePreferenceControls';
import { marketSortKeys } from '../../../Layout/TablePreferences/tablePreferenceDefinitions';
import { useTablePreferences } from '../../../Layout/TablePreferences/useTablePreferences';

export interface MarketScreenerProps {
    marketKey: string;
    watchlist: WatchedItem[];
    workspaceId: Guid;
    itemWorkspaceId?: Guid;
    /** Renders the watch control of one row. The screener does not know how watching works. */
    renderWatch?: (itemId: number, itemName: string) => ReactNode;
    addWatchlistEntry?: ReactNode;
}

type SortKey = typeof marketSortKeys[number];

const views: ScreenerView[] = [ScreenerView.All, ScreenerView.Watchlist, ScreenerView.Materials, ScreenerView.Consumables, ScreenerView.Gear, ScreenerView.Recipes];

const sortValue = (price: ScreenerPrice, key: SortKey): number | string | undefined => {
    const value = price[key];
    return value instanceof Date ? value.getTime() : value ?? undefined;
};

/** Sorts with unknown values last in either direction: a missing price is not a low price. */
const compare = (a: ScreenerPrice, b: ScreenerPrice, key: SortKey, descending: boolean): number => {
    const left = sortValue(a, key);
    const right = sortValue(b, key);
    if (left === undefined && right === undefined) return a.itemName.localeCompare(b.itemName);
    if (left === undefined) return 1;
    if (right === undefined) return -1;
    const order = typeof left === 'string' ? left.localeCompare(String(right)) : left - Number(right);
    return descending ? -order : order;
};

const ChangeCell = ({ percent }: { percent?: number }) => {
    const { percent: formatPercent } = usePricesLabels();
    return (
    <TableCell align='right' sx={{ color: percent == null || percent === 0 ? 'text.secondary' : percent > 0 ? 'success.main' : 'error.main', fontVariantNumeric: 'tabular-nums' }}>
        {formatPercent(percent)}
    </TableCell>
    );
};

/** Live price screener of one market scope. Values the source did not report are shown as a dash, never as zero. */
export const MarketScreener = ({ marketKey, workspaceId, watchlist, renderWatch, itemWorkspaceId, addWatchlistEntry }: MarketScreenerProps) => {
    const { text, format, price: formatPrice, quantity: formatQuantity, categoryLabel, plainPercent } = usePricesLabels();
    const table = useTablePreferences(workspaceId.toString(), TableId.MarketScreener);
    const columns = marketSortKeys.map(key => ({ key, numeric: key !== 'itemName' && key !== 'observedAt', ...text.screener.columns[key] }));
    const navigate = useNavigate();
    const [params] = useSearchParams();
    const [result] = ScreenerPricesInWorkspace.use({ workspaceId, marketKey });
    const names = useItemNames(itemWorkspaceId);
    const [view, setView] = useState(ScreenerView.All);
    const [search, setSearch] = useState('');
    const [onlyListed, setOnlyListed] = useState(false);
    const [hideStale, setHideStale] = useState(false);
    const { preferences } = table;
    const sortKey = marketSortKeys.find(key => key === preferences.sortBy) ?? 'itemName';
    const descending = preferences.direction === 'desc';

    const ageLimits = useEvidenceAgeLimits();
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
            .filter(({ price }) => !hideStale || freshnessOf(price.observedAt, undefined, ageLimits) !== Freshness.Stale)
            .sort((a, b) => sortKey === 'itemName'
                ? a.name.localeCompare(b.name) * (descending ? -1 : 1)
                : compare(a.price, b.price, sortKey, descending));
    }, [result.data, view, search, onlyListed, hideStale, sortKey, descending, watched, names, ageLimits]);

    const drawn = useRowWindow(rows, preferences.rowLimit, `${table.scope}:${marketKey}:${sortKey}:${descending}`);

    const sortBy = (key: SortKey) => table.change({ ...preferences,
        sortBy: key, direction: (key === sortKey ? !descending : key !== 'itemName') ? 'desc' : 'asc',
    });

    const open = (itemId: number) => {
        const next = new URLSearchParams(params);
        next.set('market', marketKey);
        navigate(`/market/items/${itemId}?${next.toString()}`);
    };

    const emptyMessage = view === ScreenerView.Watchlist && watchlist.length === 0
        ? text.screener.emptyWatchlist
        : text.screener.emptyFilter;

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <SaveCurrentView marketKey={marketKey} />
            <Tabs value={view} onChange={(_, next: ScreenerView) => setView(next)} variant='scrollable' aria-label={text.screener.viewsLabel}>
                {views.map(view => {
                    const label = text.screener.views[view];
                    return <Tab key={view} value={view} label={view === ScreenerView.Watchlist ? format.fill(text.screener.watchlistTab, { label, count: watchlist.length }) : label} />;
                })}
            </Tabs>
            {view === ScreenerView.Watchlist && addWatchlistEntry}
            <Box sx={{ display: 'flex', gap: 2, alignItems: 'center', flexWrap: 'wrap' }}>
                <TextField size='small' label={text.screener.search} value={search} onChange={event => setSearch(event.target.value)} sx={{ minWidth: { sm: 260 }, width: { xs: '100%', sm: 'auto' } }} />
                <FormControlLabel control={<Checkbox checked={onlyListed} onChange={event => setOnlyListed(event.target.checked)} />} label={text.screener.onlyListed} />
                <FormControlLabel control={<Checkbox checked={hideStale} onChange={event => setHideStale(event.target.checked)} />} label={text.screener.hideStale} />
                <Typography variant='body2' color='text.secondary' aria-live='polite'>{format.fill(text.screener.count, { shown: rows.length, total: result.data.length })}</Typography>
            </Box>
            <TablePreferenceControls table={table} headings={[...columns.map(column => column.label), text.screener.confidence, text.screener.source]} />
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={text.screener.noPrices}>
                {rows.length === 0 ? <Typography color='text.secondary'>{emptyMessage}</Typography> : (
                    <>
                    <TableContainer component={Paper} variant='outlined'>
                        <CardTable size='small' aria-label={text.screener.tableLabel}>
                            <TableHead>
                                <TableRow>
                                    {columns.filter(column => table.isVisible(column.key)).map(column => (
                                        <TableCell key={column.key} align={column.numeric ? 'right' : 'left'} sortDirection={sortKey === column.key ? (descending ? 'desc' : 'asc') : false} title={column.hint}>
                                            <TableSortLabel active={sortKey === column.key} direction={sortKey === column.key && descending ? 'desc' : 'asc'} onClick={() => sortBy(column.key)}>
                                                {column.label}
                                            </TableSortLabel>
                                        </TableCell>
                                    ))}
                                    <TableCell>{text.screener.confidence}</TableCell>
                                    <TableCell>{text.screener.source}</TableCell>
                                    {renderWatch && <TableCell>{text.screener.watch}</TableCell>}
                                </TableRow>
                            </TableHead>
                            <TableBody>
                                {drawn.shown.map(({ price, name }) => (
                                    <TableRow key={price.itemId} hover tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => open(price.itemId)} onKeyDown={event => { if ((event.key === 'Enter' || event.key === ' ') && event.target === event.currentTarget) { event.preventDefault(); open(price.itemId); } }}>
                                        <TableCell component='th' scope='row'>
                                            <Typography variant='body2'>{!price.isFixture && isItemIdLabel(price.itemId, price.itemName)
                                                ? <ItemLabel itemId={price.itemId} names={names} fallback={price.itemName} />
                                                : price.itemName}<EntityCardTrigger entity={{ kind: 'item', id: String(price.itemId) }} name={price.itemName} /></Typography>
                                            <Typography variant='caption' color='text.secondary'>{format.fill(text.screener.categoryLine, { category: categoryLabel(price.category), id: price.itemId })}</Typography>
                                            {' '}<AlertChip askCopper={price.askCopper} watched={watched.get(price.itemId)} />
                                        </TableCell>
                                        {table.isVisible('askCopper') && <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{price.askCopper == null ? <Typography variant='body2' color='text.secondary'>{text.screener.noneListed}</Typography> : formatPrice(price.askCopper)}</TableCell>}
                                        {table.isVisible('referenceCopper') && <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}><ReferencePrice price={price} /></TableCell>}
                                        {table.isVisible('depthNearAskQuantity') && <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatQuantity(price.depthNearAskQuantity)}</TableCell>}
                                        {table.isVisible('listings') && <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatQuantity(price.listings)}</TableCell>}
                                        {table.isVisible('spreadCopper') && <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{formatPrice(price.spreadCopper)}</TableCell>}
                                        {table.isVisible('change24hPercent') && <ChangeCell percent={price.change24hPercent} />}
                                        {table.isVisible('change7dPercent') && <ChangeCell percent={price.change7dPercent} />}
                                        {table.isVisible('volatilityPercent') && <TableCell align='right' sx={{ fontVariantNumeric: 'tabular-nums' }}>{price.volatilityPercent == null ? '—' : plainPercent(price.volatilityPercent)}</TableCell>}
                                        <TableCell><FreshnessChip observedAt={price.observedAt} factType={price.factType} /></TableCell>
                                        <TableCell><ConfidenceChip confidence={price.confidence} /></TableCell>
                                        <TableCell><Typography variant='body2' color={price.isFixture ? 'warning.main' : 'text.secondary'}>{price.isFixture ? format.fill(text.screener.fixtureSource, { provider: price.providerId }) : price.providerId}</Typography></TableCell>
                                        {renderWatch && <TableCell onClick={event => event.stopPropagation()}>{renderWatch(price.itemId, name)}</TableCell>}
                                    </TableRow>
                                ))}
                            </TableBody>
                        </CardTable>
                    </TableContainer>
                    <RowWindowFooter rows={drawn} />
                    </>
                )}
            </QueryState>
        </Box>
    );
};
