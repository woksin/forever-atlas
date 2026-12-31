// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { clampAgeHours, defaultAgeHours } from '../../../Design/evidence';
import { useDebounced } from '../../../Design/useDebounced';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { ReactNode, useEffect, useMemo, useRef, useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { Checkbox, ToggleGroup } from '@cratis/components/Common';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { ScreenerPricesInWorkspace } from './Screener';
import { ReferencePrice } from './ReferencePrice';
import { AlertChip } from './AlertChip';
import { ScreenerView } from './ScreenerView';
import { MarketPresets } from './MarketPresets';
import { hasSellingFilter, marketPresetFilters, type MarketPreset } from './marketPresets';
import { QueryState } from '../../../Design/QueryState';
import { RowPageControls, usePageOffset, VirtualTableBody } from '../../../Design/RowWindow';
import type { Guid } from '@cratis/fundamentals';
import { ItemLabel, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ConfidenceChip, FreshnessChip } from '../../MarketChips';
import { WatchedItem } from '../../WatchedItem';
import { usePricesLabels } from '../usePricesLabels';
import { EntityCardTrigger } from '../../../Layout/Cards/EntityCard';
import { SaveCurrentView } from '../../../Layout/SavedViews/SaveCurrentView';
import { TableId } from '../../../Layout/TablePreferences/TableId';
import { TablePreferenceControls } from '../../../Layout/TablePreferences/TablePreferenceControls';
import { marketSortKeys } from '../../../Layout/TablePreferences/tablePreferenceDefinitions';
import { useTablePreferences } from '../../../Layout/TablePreferences/useTablePreferences';
import '../PricesViews.css';
import './MarketScreener.css';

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

const ChangeCell = ({ percent }: { percent?: number }) => {
    const { percent: formatPercent } = usePricesLabels();
    const direction = percent == null || percent === 0 ? 'flat' : percent > 0 ? 'up' : 'down';
    return <td className={`prices-number market-screener__change--${direction}`}>{formatPercent(percent)}</td>;
};

/** Live price screener of one market scope. Values the source did not report are shown as a dash, never as zero. */
export const MarketScreener = ({ marketKey, workspaceId, watchlist, renderWatch, itemWorkspaceId, addWatchlistEntry }: MarketScreenerProps) => {
    const { text, format, price: formatPrice, quantity: formatQuantity, categoryLabel, plainPercent } = usePricesLabels();
    const table = useTablePreferences(workspaceId.toString(), TableId.MarketScreener);
    const columns = marketSortKeys.map(key => ({ key, numeric: key !== 'itemName' && key !== 'observedAt', ...text.screener.columns[key] }));
    const navigate = useNavigate();
    const [params] = useSearchParams();
    const [view, setView] = useState(ScreenerView.All);
    const [search, setSearch] = useState('');
    const [onlyListed, setOnlyListed] = useState(false);
    const [hideStale, setHideStale] = useState(false);
    const [preset, setPreset] = useState<MarketPreset>();
    const { preferences } = table;
    const presetSort = preset?.sortBy;
    const sortKey = marketSortKeys.find(key => key === (presetSort ?? preferences.sortBy)) ?? (presetSort ? undefined : 'itemName');
    const descending = (preset?.direction ?? preferences.direction) === 'desc';
    // A preset shows the column it sorts by, even one hidden by default; the stored column choice is not changed.
    const shows = (id: string) => table.isVisible(id) || id === presetSort;

    const ageLimits = useEvidenceAgeLimits();
    const watched = useMemo(() => new Map(watchlist.map(item => [item.itemId, item])), [watchlist]);

    const limit = preferences.rowLimit;
    const listedOnly = onlyListed || !!preset?.onlyListed;
    const term = useDebounced(search.trim().slice(0, 128), 100);
    const staleHours = hideStale ? (ageLimits ? clampAgeHours('marketStale', ageLimits.marketStale) : defaultAgeHours.marketStale) : undefined;
    const filters = marketPresetFilters(preset);
    const scope = JSON.stringify([table.scope, marketKey, itemWorkspaceId?.toString(), view, term, listedOnly, staleHours, filters, presetSort, sortKey, descending, limit, format.locale]);
    const [offset, setOffset] = usePageOffset(scope);
    const viewport = useRef<HTMLDivElement>(null);
    const serverSort = presetSort ?? sortKey ?? 'itemName';
    const sorting = useMemo(() => descending
        ? ScreenerPricesInWorkspace.sortBy[serverSort].descending
        : ScreenerPricesInWorkspace.sortBy[serverSort].ascending, [serverSort, descending]);
    const [result, setSorting] = ScreenerPricesInWorkspace.use({ workspaceId, marketKey, offset, limit,
        category: view, term, onlyListed: listedOnly, staleHours, useCatalogNames: !!itemWorkspaceId, locale: format.locale, ...filters }, sorting);
    useEffect(() => { void setSorting(sorting); }, [setSorting, sorting]);
    const ready = result.isAuthorized && result.isSuccess && result.isReady;
    const rows = ready ? result.data : [];
    const names: ItemNames = new Map(rows.filter(price => price.usesCatalogName)
        .map(price => [price.itemId, { name: price.itemName, quality: price.catalogQuality }]));

    const sortBy = (key: SortKey) => { setPreset(undefined); table.change({ ...preferences,
        sortBy: key, direction: (key === sortKey ? !descending : key !== 'itemName') ? 'desc' : 'asc',
    }); };

    const open = (itemId: number) => {
        const next = new URLSearchParams(params);
        next.set('market', marketKey);
        navigate(`/market/items/${itemId}?${next.toString()}`);
    };

    const emptyMessage = view === ScreenerView.Watchlist && watchlist.length === 0 ? text.screener.emptyWatchlist
        : offset === 0 && view === ScreenerView.All && !term && !listedOnly && !hideStale && !hasSellingFilter(preset) ? text.screener.noPrices
        : text.screener.emptyFilter;

    return (
        <div className='prices-screener'>
            <SaveCurrentView marketKey={marketKey} />
            <MarketPresets marketKey={marketKey} active={preset} preferences={preferences} onChange={setPreset} />
            <ToggleGroup value={view} onChange={next => setView(next as ScreenerView)} aria-label={text.screener.viewsLabel} className='prices-screener__views'
                options={views.map(option => {
                    const label = text.screener.views[option];
                    return { value: option, label: option === ScreenerView.Watchlist ? format.fill(text.screener.watchlistTab, { label, count: watchlist.length }) : label };
                })} />
            {view === ScreenerView.Watchlist && addWatchlistEntry}
            <div className='prices-screener__filters'>
                <LabeledTextInput label={text.screener.search} value={search} onChange={setSearch} width='260px' />
                <Checkbox label={text.screener.onlyListed} checked={onlyListed} onChange={setOnlyListed} />
                <Checkbox label={text.screener.hideStale} checked={hideStale} onChange={setHideStale} />
            </div>
            <TablePreferenceControls table={table} headings={[...columns.map(column => column.label), text.screener.confidence, text.screener.source]} />
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                {rows.length === 0 ? <p className='prices-text prices-muted'>{emptyMessage}</p> : (
                    <NativeCardTable layout='brief' observeRows aria-label={text.screener.tableLabel} regionRef={viewport} regionClassName='market-screener__viewport'>
                            <thead>
                                <tr>
                                    {columns.filter(column => shows(column.key)).map(column => (
                                        <th key={column.key} scope='col' className={column.numeric ? 'prices-number' : undefined}
                                            aria-sort={sortKey === column.key ? (descending ? 'descending' : 'ascending') : undefined} title={column.hint}>
                                            <button type='button' className='market-screener__sort' data-active={sortKey === column.key ? 'true' : undefined} onClick={() => sortBy(column.key)}>
                                                {column.label}
                                                <span aria-hidden='true' className='market-screener__sort-icon'>{sortKey === column.key ? (descending ? '↓' : '↑') : ''}</span>
                                            </button>
                                        </th>
                                    ))}
                                    <th scope='col'>{text.screener.confidence}</th>
                                    <th scope='col'>{text.screener.source}</th>
                                    {renderWatch && <th scope='col'>{text.screener.watch}</th>}
                                </tr>
                            </thead>
                            <VirtualTableBody rows={rows} scope={`${scope}:${offset}`} viewport={viewport}
                                columns={table.definition.columnIds.filter(shows).length + (renderWatch ? 1 : 0)} rowKey={price => String(price.itemId)}
                                renderRow={(price, key) => (
                                    <tr data-window-row={key} className='market-screener__row' tabIndex={0} onClick={() => open(price.itemId)} onKeyDown={event => { if ((event.key === 'Enter' || event.key === ' ') && event.target === event.currentTarget) { event.preventDefault(); open(price.itemId); } }}>
                                        <th scope='row'>
                                            <p className='prices-text'>{price.usesCatalogName
                                                ? <ItemLabel itemId={price.itemId} names={names} fallback={price.itemName} />
                                                : price.itemName}<EntityCardTrigger entity={{ kind: 'item', id: String(price.itemId) }} name={price.itemName} /></p>
                                            <span className='prices-muted-caption'>{format.fill(text.screener.categoryLine, { category: categoryLabel(price.category), id: price.itemId })}</span>
                                            {' '}<AlertChip askCopper={price.askCopper} watched={watched.get(price.itemId)} />
                                        </th>
                                        {shows('askCopper') && <td className='prices-number'>{price.askCopper == null ? <span className='prices-muted'>{text.screener.noneListed}</span> : formatPrice(price.askCopper)}</td>}
                                        {shows('referenceCopper') && <td className='prices-number'><ReferencePrice price={price} /></td>}
                                        {shows('depthNearAskQuantity') && <td className='prices-number'>{formatQuantity(price.depthNearAskQuantity)}</td>}
                                        {shows('listings') && <td className='prices-number'>{formatQuantity(price.listings)}</td>}
                                        {shows('spreadCopper') && <td className='prices-number'>{formatPrice(price.spreadCopper)}</td>}
                                        {shows('change24hPercent') && <ChangeCell percent={price.change24hPercent} />}
                                        {shows('change7dPercent') && <ChangeCell percent={price.change7dPercent} />}
                                        {shows('volatilityPercent') && <td className='prices-number'>{price.volatilityPercent == null ? '—' : plainPercent(price.volatilityPercent)}</td>}
                                        <td><FreshnessChip observedAt={price.observedAt} factType={price.factType} compact /></td>
                                        <td><ConfidenceChip confidence={price.confidence} compact /></td>
                                        <td><span className={price.isFixture ? 'prices-warning' : 'prices-muted'}>{price.isFixture ? format.fill(text.screener.fixtureSource, { provider: price.providerId }) : price.providerId}</span></td>
                                        {renderWatch && <td onClick={event => event.stopPropagation()}>{renderWatch(price.itemId, price.itemName)}</td>}
                                    </tr>
                                )}
                            />
                        </NativeCardTable>
                )}
            </QueryState>
            <RowPageControls offset={offset} limit={limit} count={rows.length} hasNext={!!rows[0]?.pageHasNext}
                ready={ready} setOffset={setOffset} />
        </div>
    );
};
