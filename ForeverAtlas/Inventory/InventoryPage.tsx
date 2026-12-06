// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useRef, useState } from 'react';
import { EmptyState } from '../Design/EmptyState';
import { useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Chip, MenuItem, Paper, Tab, TableBody, TableCell, TableContainer, TableHead, TableRow, Tabs, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { inventoryText } from './inventoryText';
import { GuildBankReference } from './GuildBank/Reference/GuildBankReference';
import { useInventoryLabels } from './useInventoryLabels';
import { ItemCostBasisPanel } from './Valuation/CostBasis/ItemCostBasisPanel';
import { useSelectedMarket } from '../Market/useSelectedMarket';
import { VendorCapturePanel } from '../Market/Selling/VendorCaptures/VendorCapturePanel';
import { InventoryForWorkspace, InventoryOverview } from './Holdings/Search/Search';
import { ItemLabel, type ItemNames, itemName, useItemNames } from './ItemCatalog/Listing/ItemLabel';
import { ItemMerchantEvidence } from './ItemCatalog/MerchantSightings/ItemMerchantEvidence';
import { ItemTimelineTrigger } from './ItemTimeline/Reviewing/ItemTimelineTrigger';
import { WhereToGetIt } from '../Farming/LootLog/Listing/WhereToGetIt';
import { useAccountRevision } from './Holdings/useAccountRevision';
import { AlsoOnDownload } from './Holdings/AlsoOn/AlsoOnDownload';
import { TooltipPricesDownload } from '../Addon/TooltipPrices/TooltipPricesDownload';
import { DirectTransferPlanner } from './Transfers/Plan/DirectTransferPlanner';
import { TransferChecklistPanel } from './Transfers/Checklist/TransferChecklistPanel';
import { AvailabilityPolicyEditor } from './Availability/Policy/AvailabilityPolicyEditor';
import { ReserveEditor } from './Reservations/Reserve/ReserveEditor';
import { RestockSection } from './Restock/RestockSection';
import { VendorRunSection } from './Restock/VendorRun/VendorRunSection';
import { MailRoutingSection } from './MailRouting/MailRoutingSection';
import { InTransitSection } from './OutgoingMail/Transit/InTransitSection';
import { NoHoldingsYet } from '../Workshop/Demo/Load/NoHoldingsYet';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CompletenessChip } from '../Design/CompletenessChip';
import { DemoChip, FixtureNotice, KnowledgeChip, Money, Panel, observedLabel } from '../Design/Planning';
import { QueryState } from '../Design/QueryState';
import { useRefreshOn } from '../Design/useRefreshOn';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { stackedFormSx } from '../Design/responsive';
import { RowPageControls, rowViewportSx, usePageOffset, VirtualTableBody } from '../Design/RowWindow';
import { CardTable } from '../Design/CardTable';
import { useDebounced } from '../Design/useDebounced';
import { EntityCardTrigger } from '../Layout/Cards/EntityCard';
import { TableId } from '../Layout/TablePreferences/TableId';
import { TablePreferenceControls } from '../Layout/TablePreferences/TablePreferenceControls';
import { useTablePreferences } from '../Layout/TablePreferences/useTablePreferences';

type Row = InventoryOverview['rows'][number];
type Total = InventoryOverview['totals'][number];
type Location = InventoryOverview['locations'][number];
type Currency = InventoryOverview['currencies'][number];

const tabKeys = ['all', 'bags', 'bank', 'equipped', 'mail', 'auction', 'totals', 'restock', 'vendorRun', 'currencies', 'sources', 'routing', 'checklist'] as const;

type TabKey = typeof tabKeys[number];

const pageSize = 100;
const guidPattern = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;

const InventoryPager = ({ page, count, setOffset, limit = pageSize }: { page: InventoryOverview; count: number; setOffset: (offset: number) => void; limit?: number }) => {
    const { text, format } = useInventoryLabels();
    return (
        <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1, mt: 1 }}>
            <Typography role='status' variant='body2' color='text.secondary'>
                {format.fill(text.view.showing, { shown: count, total: page.totalRowCount })}
            </Typography>
            <Button size='small' disabled={page.offset === 0} onClick={() => setOffset(Math.max(0, page.offset - limit))}>{text.view.previousPage}</Button>
            <Button size='small' disabled={page.offset + count >= page.totalRowCount || count === 0} onClick={() => setOffset(page.offset + limit)}>{text.view.nextPage}</Button>
        </Box>
    );
};

const selectButtonSx = { minWidth: 0, p: 0, textAlign: 'left', textTransform: 'none', justifyContent: 'flex-start' } as const;

const HoldingsTable = ({ rows, scope, names, selectedItemId, onSelect, table }: { scope: string; rows: Row[]; names?: ItemNames; selectedItemId?: number; onSelect: (itemId: number) => void; table: ReturnType<typeof useTablePreferences> }) => {
    const { text, format, qty, locationLabel, listingLabel, bindingLabel, transferableLabel } = useInventoryLabels();
    const viewport = useRef<HTMLDivElement>(null);
    return (
    <>
    <TableContainer component={Paper} variant='outlined' ref={viewport} tabIndex={0} sx={rowViewportSx}>
        <CardTable observeRows size='small' aria-label={text.holdings.aria}>
            <TableHead>
                <TableRow>
                    {table.definition.columnIds.map((id, index) => table.isVisible(id) && (
                        <TableCell key={id} sortDirection={table.preferences.sortBy === id ? table.preferences.direction : false}>{text.holdings.headings[index]}</TableCell>
                    ))}
                </TableRow>
            </TableHead>
            <VirtualTableBody rows={rows} scope={scope} viewport={viewport}
                columns={table.preferences.visibleColumns.length}
                rowKey={(row, index) => `${row.characterId}:${row.location}:${row.itemId}:${row.location === 'auction' ? row.auctionId ?? `missing:${index}` : ''}`}
                renderRow={(row, key) => (
                    <TableRow data-window-row={key} hover selected={row.itemId === selectedItemId}>
                        <TableCell component='th' scope='row'><Button size='small' aria-pressed={row.itemId === selectedItemId} sx={selectButtonSx} onClick={() => onSelect(row.itemId)}><ItemLabel itemId={row.itemId} names={names} fallback={row.itemName} /></Button><EntityCardTrigger entity={{ kind: 'item', id: String(row.itemId) }} name={itemName(row.itemId, names, row.itemName)} /></TableCell>
                        {table.isVisible('itemId') && <TableCell>{row.itemId}</TableCell>}
                        {table.isVisible('character') && <TableCell>{row.characterName}<EntityCardTrigger entity={{ kind: 'character', id: row.characterId.toString() }} name={row.characterName} /></TableCell>}
                        {table.isVisible('location') && <TableCell>{locationLabel(row.location)}</TableCell>}
                        {table.isVisible('quantity') && <TableCell>{qty(row.quantity)}</TableCell>}
                        {table.isVisible('stacks') && <TableCell>{row.stacks}</TableCell>}
                        {table.isVisible('binding') && <TableCell>{bindingLabel(row)}</TableCell>}
                        {table.isVisible('transferable') && <TableCell>{transferableLabel(row)}</TableCell>}
                        {table.isVisible('listing') && <TableCell>{listingLabel(row)}</TableCell>}
                        <TableCell><Box sx={{ display: 'flex', gap: 0.5 }}><KnowledgeChip knowledge={row.knowledge} /><CompletenessChip completeness={row.completeness} /></Box></TableCell>
                        <TableCell>{observedLabel(row.observedAt, format.locale)}</TableCell>
                    </TableRow>
                )}
            />
        </CardTable>
    </TableContainer>
    </>
    );
};

const TotalsTable = ({ totals, names, selectedItemId, onSelect, table }: { totals: Total[]; names?: ItemNames; selectedItemId?: number; onSelect: (itemId: number) => void; table: ReturnType<typeof useTablePreferences> }) => {
    const { text, format, qty } = useInventoryLabels();
    const atLeast = (total: Total, value: number) => total.isLowerBound ? format.fill(text.totals.atLeast, { value: qty(value) }) : qty(value);
    return (
    <>
    <TableContainer component={Paper} variant='outlined'>
        <CardTable size='small' aria-label={text.totals.aria}>
            <TableHead>
                <TableRow>
                    {table.definition.columnIds.map((id, index) => table.isVisible(id) && (
                        <TableCell key={id} sortDirection={table.preferences.sortBy === id ? table.preferences.direction : false}>{text.totals.headings[index]}</TableCell>
                    ))}
                </TableRow>
            </TableHead>
            <TableBody>
                {totals.map(total => (
                    <TableRow key={total.itemId} hover selected={total.itemId === selectedItemId}>
                        <TableCell component='th' scope='row'><Button size='small' aria-pressed={total.itemId === selectedItemId} sx={selectButtonSx} onClick={() => onSelect(total.itemId)}><ItemLabel itemId={total.itemId} names={names} fallback={total.itemName} /></Button><EntityCardTrigger entity={{ kind: 'item', id: String(total.itemId) }} name={itemName(total.itemId, names, total.itemName)} /></TableCell>
                        {table.isVisible('known') && <TableCell>{qty(total.knownQuantity)}</TableCell>}
                        {table.isVisible('stale') && <TableCell>{qty(total.staleQuantity)}</TableCell>}
                        {table.isVisible('transferable') && <TableCell>{atLeast(total, total.transferableQuantity)}</TableCell>}
                        {table.isVisible('equipped') && <TableCell>{qty(total.equippedQuantity)}</TableCell>}
                        {table.isVisible('mail') && <TableCell>{qty(total.mailQuantity)}</TableCell>}
                        {table.isVisible('mailbox') && <TableCell>{qty(total.mailboxAvailableQuantity)}</TableCell>}
                        {table.isVisible('listed') && <TableCell>{qty(total.listedQuantity)}</TableCell>}
                        {table.isVisible('recoverable') && <TableCell>{total.recoverableListingQuantity > 0 ? qty(total.recoverableListingQuantity) : text.common.dash}</TableCell>}
                        {table.isVisible('reserve') && <TableCell>{total.reserveQuantity > 0 ? qty(total.reserveQuantity) : text.common.dash}{total.reserveShortfall > 0 && <Chip size='small' color='warning' label={format.fill(text.totals.shortBy, { count: total.reserveShortfall })} sx={{ ml: 1 }} />}</TableCell>}
                        {table.isVisible('earmark') && <TableCell>{total.earmark || text.common.dash}</TableCell>}
                        {table.isVisible('available') && <TableCell>{atLeast(total, total.availableAfterReserve)}</TableCell>}
                        {table.isVisible('holders') && <TableCell>{total.holderCount}</TableCell>}
                    </TableRow>
                ))}
            </TableBody>
        </CardTable>
    </TableContainer>
    </>
    );
};

const SourcesTable = ({ locations }: { locations: Location[] }) => {
    const { text, format, locationLabel } = useInventoryLabels();
    return (
    <TableContainer component={Paper} variant='outlined'>
        <CardTable size='small' aria-label={text.sources.aria}>
            <TableHead>
                <TableRow>
                    {text.sources.headings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {locations.map(location => (
                    <TableRow key={`${location.characterId}:${location.location}`}>
                        <TableCell component='th' scope='row'>{location.characterName}</TableCell>
                        <TableCell>{locationLabel(location.location)}</TableCell>
                        <TableCell><CompletenessChip completeness={location.completeness} /></TableCell>
                        <TableCell><KnowledgeChip knowledge={location.knowledge} /></TableCell>
                        <TableCell>{observedLabel(location.observedAt, format.locale)}</TableCell>
                        <TableCell>{location.source || text.common.dash}</TableCell>
                        <TableCell>{location.knowledge === 'unknown' ? text.common.unknown : location.distinctItems}</TableCell>
                        <TableCell>{location.note || text.common.dash}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </CardTable>
    </TableContainer>
    );
};

const CurrenciesTable = ({ currencies }: { currencies: Currency[] }) => {
    const { text, format, qty } = useInventoryLabels();
    return (
    <TableContainer component={Paper} variant='outlined'>
        <CardTable size='small' aria-label={text.currencies.aria}>
            <TableHead>
                <TableRow>
                    {text.currencies.headings.map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {currencies.map(currency => (
                    <TableRow key={currency.characterId.toString()}>
                        <TableCell component='th' scope='row'>{currency.characterName}</TableCell>
                        <TableCell><Money copper={currency.copper} /></TableCell>
                        <TableCell>{(currency.currencies ?? []).length === 0 ? text.common.dash : currency.currencies.map(entry => format.fill(text.currencies.entry, { name: entry.name ?? format.fill(text.currencies.fallbackName, { id: entry.currencyId }), quantity: qty(entry.quantity) })).join(', ')}</TableCell>
                        <TableCell><CompletenessChip completeness={currency.completeness} /></TableCell>
                        <TableCell><KnowledgeChip knowledge={currency.knowledge} /></TableCell>
                        <TableCell>{observedLabel(currency.observedAt, format.locale)}</TableCell>
                        <TableCell>{currency.source || text.common.dash}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </CardTable>
    </TableContainer>
    );
};

const ItemDetail = ({ workspaceId, itemId, names, rows, total, recipients, revision }: { workspaceId: Guid; itemId: number; names?: ItemNames; rows: Row[]; total?: Total; recipients: Location[]; revision: string }) => {
    const { text, format, qty, locationLabel, listingLabel, bindingLabel, notTransferableReasonLabel } = useInventoryLabels();
    const detail = text.detail;
    const { selected: market, isLoading: marketLoading } = useSelectedMarket();
    const first = rows[0];
    const fixtureName = first?.itemName ?? total?.itemName;
    const usedIn = first?.usedInRecipes ?? [];
    const observedInStorage = qty((total?.knownQuantity ?? 0) + (total?.staleQuantity ?? 0));
    return (
        <Panel title={<ItemLabel itemId={itemId} names={names} fallback={fixtureName} />} aside={<Chip size='small' variant='outlined' label={format.fill(detail.itemId, { id: itemId })} />}>
            {!fixtureName && <Alert severity='info' variant='outlined'>{names?.has(itemId)
                ? detail.nameObserved
                : detail.notInCatalog}</Alert>}
            <Box sx={{ display: 'flex', gap: 3, flexWrap: 'wrap' }}>
                <Box>
                    <Typography variant='subtitle2' color='text.secondary'>{detail.whereObserved}</Typography>
                    {rows.length === 0 && <Typography variant='body2'>{detail.notObserved}</Typography>}
                    {rows.map(row => (
                        <Typography key={`${row.characterId}:${row.location}:${row.buyoutCopper ?? ''}:${row.quantity}`} variant='body2'>
                            {format.fill(detail.observation, {
                                character: row.characterName,
                                location: locationLabel(row.location).toLowerCase(),
                                quantity: qty(row.quantity),
                                observed: observedLabel(row.observedAt, format.locale).toLowerCase(),
                                stale: row.knowledge === 'stale' ? detail.staleSuffix : '',
                                transfer: row.isTransferable ? '' : format.fill(detail.notTransferableSuffix, { reason: notTransferableReasonLabel(row) }),
                                listing: row.location === 'auction' ? format.fill(detail.listingSuffix, { listing: listingLabel(row) }) : '',
                            })}
                            {((row.boundQuantity ?? 0) > 0 || (row.bindingBreakdown?.length ?? 0) > 0) && ` · ${bindingLabel(row)}`}
                        </Typography>
                    ))}
                </Box>
                <Box>
                    <Typography variant='subtitle2' color='text.secondary'>{detail.vendorValue}</Typography>
                    <Typography variant='body2'><Money copper={first?.vendorSellCopper} /> {first?.vendorSellCopper !== undefined && first?.vendorSellCopper !== null ? detail.fixtureValue : ''}</Typography>
                </Box>
                <Box>
                    <Typography variant='subtitle2' color='text.secondary'>{detail.reagentIn}</Typography>
                    <Typography variant='body2'>{usedIn.length > 0 ? usedIn.join(', ') : detail.noRecipe}</Typography>
                </Box>
            </Box>
            {total && (
                <Typography variant='body2'>
                    {format.fill(detail.totalObserved, { amount: total.isLowerBound ? format.fill(text.totals.atLeast, { value: observedInStorage }).toLowerCase() : observedInStorage })}
                    {total.staleQuantity > 0 ? format.fill(detail.totalStale, { count: qty(total.staleQuantity) }) : ''}.
                    {total.mailboxAvailableQuantity > 0 ? format.fill(detail.totalMailbox, { count: qty(total.mailboxAvailableQuantity) }) : ''}
                    {total.recoverableListingQuantity > 0 ? format.fill(detail.totalRecoverable, { count: qty(total.recoverableListingQuantity) }) : ''}
                    {total.isLowerBound ? detail.totalLowerBound : ''}
                </Typography>
            )}
            <ItemCostBasisPanel workspaceId={workspaceId} itemId={itemId} marketKey={market?.key ?? ''} marketLoading={marketLoading} />
            <Box><ItemTimelineTrigger workspaceId={workspaceId} itemId={itemId} label={itemName(itemId, names, fixtureName)} /></Box>
            <VendorCapturePanel key={`vendor:${itemId}`} workspaceId={workspaceId} itemId={itemId} />
            <ItemMerchantEvidence workspaceId={workspaceId} itemId={itemId} />
            <WhereToGetIt key={`sources:${itemId}`} workspaceId={workspaceId} itemId={itemId} />
            <ReserveEditor key={itemId} workspaceId={workspaceId} itemId={itemId} quantity={total?.reserveQuantity ?? 0} earmark={total?.earmark ?? ''} />
            <DirectTransferPlanner key={`transfer:${itemId}`} workspaceId={workspaceId} itemId={itemId} recipients={recipients} revision={revision} />
            <Typography variant='caption' color='text.secondary'>{detail.marketDepth}</Typography>
        </Panel>
    );
};

const SelectedItem = ({ workspaceId, itemId, names, recipients, revision }: { workspaceId: Guid; itemId: number; names?: ItemNames; recipients: Location[]; revision: string }) => {
    const [offset, setOffset] = useState(0);
    const args = { workspaceId, itemId, offset, limit: pageSize };
    const [result, refresh] = InventoryForWorkspace.use(args);
    useRefreshOn(revision, () => { refresh(args); });
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {result.hasData && result.data && <>
                <ItemDetail workspaceId={workspaceId} itemId={itemId} names={names} rows={result.data.rows} total={result.data.totals[0]} recipients={recipients} revision={revision} />
                <InventoryPager page={result.data} count={result.data.rows.length} setOffset={setOffset} />
            </>}
        </QueryState>
    );
};

const InventoryView = ({ workspaceId }: { workspaceId: Guid }) => {
    const summaryArgs = { workspaceId, view: 'summary', offset: 0, limit: 1 };
    const [overview, refresh] = InventoryForWorkspace.use(summaryArgs);
    const { text, format, locationLabel } = useInventoryLabels();
    const tabs = tabKeys.map(key => ({ key, label: text.tabs[key] }));
    const { revision } = useAccountRevision(workspaceId);
    const [params, setParams] = useSearchParams();
    const tab = tabKeys.find(key => key === params.get('tab')) ?? 'all';
    const setTab = (value: TabKey) => setParams(previous => {
        const next = new URLSearchParams(previous);
        if (value === 'all') next.delete('tab'); else next.set('tab', value);
        return next;
    });
    const [search, setSearch] = useState('');
    const [state, setState] = useState('any');
    const [selectedItemId, setSelectedItemId] = useState<number>();
    const characters = useCharacterNames(workspaceId.toString());
    const filter = useCharacterFilter(characters);

    const term = useDebounced(search.trim().slice(0, 128), 100);
    const showsRows = tab === 'all' || tab === 'bags' || tab === 'bank' || tab === 'equipped' || tab === 'mail' || tab === 'auction';
    const table = useTablePreferences(workspaceId.toString(), tab === 'totals' ? TableId.InventoryTotals : TableId.InventoryHoldings);
    const hasPreferences = showsRows || tab === 'totals';
    const { rowLimit, sortBy, direction } = table.preferences;
    const limit = hasPreferences ? rowLimit : pageSize;
    const hasPage = showsRows || tab === 'totals' || tab === 'restock';
    const selectedCharacter = filter.characterId && guidPattern.test(filter.characterId) ? Guid.parse(filter.characterId) : undefined;
    const pageKey = JSON.stringify([tab, term, state, filter.characterId, table.scope, limit, sortBy, direction]);
    const [offset, setOffset] = usePageOffset(pageKey);
    const args = {
        workspaceId, characterId: showsRows ? selectedCharacter : undefined, view: showsRows ? 'holdings' : tab,
        location: showsRows && tab !== 'all' ? tab : undefined,
        knowledge: showsRows && state !== 'any' ? state : undefined,
        term: term || undefined,
        offset, limit,
        sortBy: hasPreferences && sortBy ? sortBy : undefined,
        descending: hasPreferences && sortBy ? direction === 'desc' : undefined,
    };
    const [page, refreshPage] = InventoryForWorkspace.when(hasPage).use(args);

    useRefreshOn(revision, () => {
        refresh(summaryArgs);
        if (hasPage) refreshPage(args);
    });

    const data = overview.hasData ? overview.data : undefined;
    const names = useItemNames(data?.isDemo ? undefined : workspaceId);
    const locations = data?.locations ?? [];
    const ofCharacter = (characterId: { toString(): string }) => !filter.characterId || characterId.toString() === filter.characterId;
    const shownLocations = locations.filter(location => ofCharacter(location.characterId));
    const shownCurrencies = (data?.currencies ?? []).filter(currency => ofCharacter(currency.characterId));
    const unknownForTab = shownLocations.filter(location => location.location === tab && location.knowledge === 'unknown');
    const pageData = page.hasData && page.data?.offset === args.offset ? page.data : undefined;

    const holdings = (
        <QueryState isPerforming={overview.isPerforming} hasData={overview.hasData} isAuthorized={overview.isAuthorized} isSuccess={overview.isSuccess}>
            {data && locations.length === 0 && <NoHoldingsYet what='are no holdings' />}
            {data && !(locations.length === 0) && (
                <>
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                        {data.isDemo && <DemoChip />}
                        <Typography variant='body2' color='text.secondary'>{text.view.observedNote}</Typography>
                    </Box>
                    <FixtureNotice version={data.catalogVersion} />
                    {tab !== 'vendorRun' && <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', ...stackedFormSx }}>
                        <TextField size='small' label={text.view.searchLabel} value={search} onChange={event => setSearch(event.target.value)} sx={{ flex: '1 1 280px' }} />
                        <TextField size='small' select label={text.view.stateLabel} value={state} onChange={event => setState(event.target.value)} sx={{ width: { xs: '100%', sm: 180 } }}>
                            <MenuItem value='any'>{text.view.stateAny}</MenuItem>
                            <MenuItem value='known'>{text.view.stateKnown}</MenuItem>
                            <MenuItem value='stale'>{text.view.stateStale}</MenuItem>
                        </TextField>
                    </Box>}
                    <CharacterFilterSelect characters={characters} filter={filter} />
                    {tab !== 'vendorRun' && <AvailabilityPolicyEditor workspaceId={workspaceId} />}
                    <Tabs value={tab} onChange={(_, value: TabKey) => setTab(value)} variant='scrollable' aria-label={text.page.viewsAria}>
                        {tabs.map(entry => <Tab key={entry.key} value={entry.key} label={entry.label} />)}
                    </Tabs>
                    <InTransitSection tab={tab} workspaceId={workspaceId} names={names} characterId={filter.characterId} search={search} />
                    {(tab === 'mail' || tab === 'auction') && (
                        <Alert severity='info' variant='outlined'>
                            {(tab === 'mail' ? text.view.mailNotice : text.view.auctionNotice) + text.view.escrowNotice}
                        </Alert>
                    )}
                    {(tab === 'bags' || tab === 'bank' || tab === 'equipped' || tab === 'mail' || tab === 'auction') && unknownForTab.length > 0 && (
                        <Alert severity='warning' variant='outlined'>
                            {format.fill(text.view.unknownFor, { characters: unknownForTab.map(location => location.characterName).join(', '), location: locationLabel(tab).toLowerCase() })}
                        </Alert>
                    )}
                    {hasPreferences && <TablePreferenceControls key={tab === 'totals' ? 'totals' : 'holdings'}
                        table={table} headings={tab === 'totals' ? text.totals.headings : text.holdings.headings} />}
                    {hasPage && (
                        <QueryState isPerforming={page.isPerforming} hasData={page.hasData} isAuthorized={page.isAuthorized} isSuccess={page.isSuccess}>
                            {pageData && showsRows && <>
                                {pageData.rows.length > 0
                                    ? <HoldingsTable scope={`${pageKey}:${args.offset}`} rows={pageData.rows} names={names} selectedItemId={selectedItemId} onSelect={setSelectedItemId} table={table} />
                                    : <Typography color='text.secondary'>{data.hasHoldings ? text.view.noMatches : text.view.noHoldings}</Typography>}
                            </>}
                            {pageData && tab === 'totals' && <>
                                <Typography variant='body2' color='text.secondary'>{text.view.totalsIntro}</Typography>
                                {filter.characterId && <Alert severity='info' variant='outlined'>{text.view.totalsUnfiltered}</Alert>}
                                {pageData.totals.length > 0
                                    ? <TotalsTable totals={pageData.totals} names={names} selectedItemId={selectedItemId} onSelect={setSelectedItemId} table={table} />
                                    : <Typography color='text.secondary'>{text.view.noItems}</Typography>}
                                <InventoryPager page={pageData} count={pageData.totals.length} setOffset={setOffset} limit={limit} />
                            </>}
                            {pageData && tab === 'restock' && <>
                                <InventoryPager page={pageData} count={pageData.observedItems.length} setOffset={setOffset} />
                                <RestockSection workspaceId={workspaceId} names={names} observedItems={pageData.observedItems} characters={characters} characterId={filter.characterId} />
                            </>}
                        </QueryState>
                    )}
                    {showsRows && <RowPageControls offset={args.offset} limit={limit} count={pageData?.rows.length ?? 0}
                        total={pageData?.totalRowCount} hasNext={!!pageData && args.offset + pageData.rows.length < pageData.totalRowCount}
                        ready={page.isAuthorized && page.isSuccess && !!pageData} setOffset={setOffset} />}
                    {tab === 'vendorRun' && <VendorRunSection key={selectedCharacter?.toString()} workspaceId={workspaceId} characterId={selectedCharacter} names={names} />}
                    {tab === 'currencies' && <CurrenciesTable currencies={shownCurrencies} />}
                    {tab === 'sources' && (
                        <>
                            <SourcesTable locations={shownLocations} />
                            {!data.isDemo && <>
                                <AlsoOnDownload workspaceId={workspaceId} />
                                <TooltipPricesDownload workspaceId={workspaceId} />
                            </>}
                        </>
                    )}
                    {tab === 'routing' && <MailRoutingSection workspaceId={workspaceId} characters={characters} names={names} />}
                    {tab === 'checklist' && <TransferChecklistPanel workspaceId={workspaceId} characters={characters} names={names} />}
                    {selectedItemId !== undefined && tab !== 'currencies' && tab !== 'sources' && tab !== 'restock' && tab !== 'vendorRun' && tab !== 'routing' && tab !== 'checklist' && (
                        <SelectedItem key={selectedItemId} names={names} recipients={locations.filter(location => location.location === 'bags')} revision={revision} workspaceId={workspaceId} itemId={selectedItemId} />
                    )}
                </>
            )}
        </QueryState>
    );
    return <>
        {holdings}
        <GuildBankReference workspaceId={workspaceId} names={names} characters={characters} />
    </>;
};

export const InventoryPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    const { page } = useTranslation(inventoryText);
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{page.title}</Typography>
            {selected ? <InventoryView key={selected.id.toString()} workspaceId={selected.id} /> : isLoading ? <Typography color='text.secondary'>{page.loading}</Typography> : <EmptyState reason='noImport' section='inventory' message={page.noWorkspace} />}
        </Box>
    );
};
