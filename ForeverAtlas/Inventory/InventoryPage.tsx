// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useRef, useState } from 'react';
import { AtlasLink } from '../Design/AtlasLink';
import { EmptyState } from '../Design/EmptyState';
import { useSearchParams } from 'react-router-dom';
import { useTranslation } from '@cratis/arc.react';
import { Button, Tabs, TextInput } from '@cratis/components/Common';
import { Dropdown } from '@cratis/components/Dropdown';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { inventoryText } from './inventoryText';
import { GuildBankChangesPanel } from './GuildBank/Changes/GuildBankChangesPanel';
import { GuildBankReference } from './GuildBank/Reference/GuildBankReference';
import { useInventoryLabels } from './useInventoryLabels';
import { ItemCostBasisPanel } from './Valuation/CostBasis/ItemCostBasisPanel';
import { LiquidationPanel } from './Valuation/Liquidation/LiquidationPanel';
import { useSelectedMarket } from '../Market/useSelectedMarket';
import { VendorCapturePanel } from '../Market/Selling/VendorCaptures/VendorCapturePanel';
import { InventoryForWorkspace, InventoryOverview } from './Holdings/Search/Search';
import { ItemLabel, type ItemNames, itemName, useItemNames } from './ItemCatalog/Listing/ItemLabel';
import { ItemMerchantEvidence } from './ItemCatalog/MerchantSightings/ItemMerchantEvidence';
import { UnnamedItems } from './ItemCatalog/UnnamedItems/UnnamedItems';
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
import './inventory.css';
import { RowPageControls, usePageOffset, VirtualTableBody } from '../Design/RowWindow';
import { NativeCardTable } from '../Design/NativeCardTable';
import { useDebounced } from '../Design/useDebounced';
import { EntityCardTrigger } from '../Layout/Cards/EntityCard';
import { TableId } from '../Layout/TablePreferences/TableId';
import { TablePreferenceControls } from '../Layout/TablePreferences/TablePreferenceControls';
import { useTablePreferences } from '../Layout/TablePreferences/useTablePreferences';
import { BagExplorer } from './Explore/BagExplorer';
import { bagExplorerText } from './Explore/bagExplorerText';

type Row = InventoryOverview['rows'][number];
type Total = InventoryOverview['totals'][number];
type Location = InventoryOverview['locations'][number];
type Currency = InventoryOverview['currencies'][number];

const tabKeys = ['all', 'explore', 'bags', 'bank', 'equipped', 'mail', 'auction', 'totals', 'restock', 'vendorRun', 'currencies', 'sources', 'routing', 'checklist'] as const;

type TabKey = typeof tabKeys[number];

const pageSize = 100;
const guidPattern = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;

const InventoryPager = ({ page, count, setOffset, limit = pageSize }: { page: InventoryOverview; count: number; setOffset: (offset: number) => void; limit?: number }) => {
    const { text, format } = useInventoryLabels();
    return (
        <div className='inventory-row inventory-row--top'>
            <p role='status' className='inventory-body inventory-secondary'>
                {format.fill(text.view.showing, { shown: count, total: page.totalRowCount })}
            </p>
            <Button size='small' variant='ghost' disabled={page.offset === 0} onClick={() => setOffset(Math.max(0, page.offset - limit))}>{text.view.previousPage}</Button>
            <Button size='small' variant='ghost' disabled={page.offset + count >= page.totalRowCount || count === 0} onClick={() => setOffset(page.offset + limit)}>{text.view.nextPage}</Button>
        </div>
    );
};

const sortOf = (table: ReturnType<typeof useTablePreferences>, id: string) =>
    table.preferences.sortBy === id ? (table.preferences.direction === 'asc' ? 'ascending' : 'descending') : undefined;

const HoldingsTable = ({ rows, scope, names, selectedItemId, onSelect, table }: { scope: string; rows: Row[]; names?: ItemNames; selectedItemId?: number; onSelect: (itemId: number) => void; table: ReturnType<typeof useTablePreferences> }) => {
    const { text, format, qty, locationLabel, listingLabel, bindingLabel, transferableLabel } = useInventoryLabels();
    const viewport = useRef<HTMLDivElement>(null);
    return (
        <NativeCardTable observeRows aria-label={text.holdings.aria} regionRef={viewport} regionClassName='inventory-table-region inventory-table-viewport'>
            <thead>
                <tr>
                    {table.definition.columnIds.map((id, index) => table.isVisible(id) && (
                        <th scope='col' key={id} aria-sort={sortOf(table, id)}>{text.holdings.headings[index]}</th>
                    ))}
                </tr>
            </thead>
            <VirtualTableBody rows={rows} scope={scope} viewport={viewport}
                columns={table.preferences.visibleColumns.length}
                rowKey={(row, index) => `${row.characterId}:${row.location}:${row.itemId}:${row.location === 'auction' ? row.auctionId ?? `missing:${index}` : ''}`}
                renderRow={(row, key) => (
                    <tr data-window-row={key} className='inventory-table__selectable' data-selected={row.itemId === selectedItemId ? 'true' : undefined}>
                        <th scope='row'><Button size='small' variant='ghost' pt={{ root: { className: 'inventory-select-button' } }} aria-pressed={row.itemId === selectedItemId} onClick={() => onSelect(row.itemId)}><ItemLabel itemId={row.itemId} names={names} fallback={row.itemName} /></Button><EntityCardTrigger entity={{ kind: 'item', id: String(row.itemId) }} name={itemName(row.itemId, names, row.itemName)} /></th>
                        {table.isVisible('itemId') && <td>{row.itemId}</td>}
                        {table.isVisible('character') && <td>{row.characterName}<EntityCardTrigger entity={{ kind: 'character', id: row.characterId.toString() }} name={row.characterName} /></td>}
                        {table.isVisible('location') && <td>{locationLabel(row.location)}</td>}
                        {table.isVisible('quantity') && <td>{qty(row.quantity)}</td>}
                        {table.isVisible('stacks') && <td>{row.stacks}</td>}
                        {table.isVisible('binding') && <td>{bindingLabel(row)}</td>}
                        {table.isVisible('transferable') && <td>{transferableLabel(row)}</td>}
                        {table.isVisible('listing') && <td>{listingLabel(row)}</td>}
                        <td><div className='inventory-row inventory-row--tight'><KnowledgeChip knowledge={row.knowledge} /><CompletenessChip completeness={row.completeness} /></div></td>
                        <td>{observedLabel(row.observedAt, format.locale)}</td>
                    </tr>
                )}
            />
        </NativeCardTable>
    );
};

const TotalsTable = ({ totals, names, selectedItemId, onSelect, table }: { totals: Total[]; names?: ItemNames; selectedItemId?: number; onSelect: (itemId: number) => void; table: ReturnType<typeof useTablePreferences> }) => {
    const { text, format, qty } = useInventoryLabels();
    const atLeast = (total: Total, value: number) => total.isLowerBound ? format.fill(text.totals.atLeast, { value: qty(value) }) : qty(value);
    return (
    <>
        <NativeCardTable regionClassName='inventory-table-region' aria-label={text.totals.aria}>
            <thead>
                <tr>
                    {table.definition.columnIds.map((id, index) => table.isVisible(id) && (
                        <th scope='col' key={id} aria-sort={sortOf(table, id)}>{text.totals.headings[index]}</th>
                    ))}
                </tr>
            </thead>
            <tbody>
                {totals.map(total => (
                    <tr key={total.itemId} className='inventory-table__selectable' data-selected={total.itemId === selectedItemId ? 'true' : undefined}>
                        <th scope='row'><Button size='small' variant='ghost' pt={{ root: { className: 'inventory-select-button' } }} aria-pressed={total.itemId === selectedItemId} onClick={() => onSelect(total.itemId)}><ItemLabel itemId={total.itemId} names={names} fallback={total.itemName} /></Button><EntityCardTrigger entity={{ kind: 'item', id: String(total.itemId) }} name={itemName(total.itemId, names, total.itemName)} /></th>
                        {table.isVisible('known') && <td>{qty(total.knownQuantity)}</td>}
                        {table.isVisible('stale') && <td>{qty(total.staleQuantity)}</td>}
                        {table.isVisible('transferable') && <td>{atLeast(total, total.transferableQuantity)}</td>}
                        {table.isVisible('equipped') && <td>{qty(total.equippedQuantity)}</td>}
                        {table.isVisible('mail') && <td>{qty(total.mailQuantity)}</td>}
                        {table.isVisible('mailbox') && <td>{qty(total.mailboxAvailableQuantity)}</td>}
                        {table.isVisible('listed') && <td>{qty(total.listedQuantity)}</td>}
                        {table.isVisible('recoverable') && <td>{total.recoverableListingQuantity > 0 ? qty(total.recoverableListingQuantity) : text.common.dash}</td>}
                        {table.isVisible('reserve') && <td>{total.reserveQuantity > 0 ? qty(total.reserveQuantity) : text.common.dash}{total.reserveShortfall > 0 && <Tag severity='warn' value={format.fill(text.totals.shortBy, { count: total.reserveShortfall })} />}</td>}
                        {table.isVisible('earmark') && <td>{total.earmark || text.common.dash}</td>}
                        {table.isVisible('available') && <td>{atLeast(total, total.availableAfterReserve)}</td>}
                        {table.isVisible('holders') && <td>{total.holderCount}</td>}
                    </tr>
                ))}
            </tbody>
        </NativeCardTable>
    </>
    );
};

const SourcesTable = ({ locations }: { locations: Location[] }) => {
    const { text, format, locationLabel } = useInventoryLabels();
    return (
        <NativeCardTable regionClassName='inventory-table-region' aria-label={text.sources.aria}>
            <thead>
                <tr>
                    {text.sources.headings.map(heading => <th scope='col' key={heading}>{heading}</th>)}
                </tr>
            </thead>
            <tbody>
                {locations.map(location => (
                    <tr key={`${location.characterId}:${location.location}`}>
                        <th scope='row'>{location.characterName}</th>
                        <td>{locationLabel(location.location)}</td>
                        <td><CompletenessChip completeness={location.completeness} /></td>
                        <td><KnowledgeChip knowledge={location.knowledge} /></td>
                        <td>{observedLabel(location.observedAt, format.locale)}</td>
                        <td>{location.source || text.common.dash}</td>
                        <td>{location.knowledge === 'unknown' ? text.common.unknown : location.distinctItems}</td>
                        <td>{location.note || text.common.dash}</td>
                    </tr>
                ))}
            </tbody>
        </NativeCardTable>
    );
};

const CurrenciesTable = ({ currencies }: { currencies: Currency[] }) => {
    const { text, format, qty } = useInventoryLabels();
    return (
        <NativeCardTable regionClassName='inventory-table-region' aria-label={text.currencies.aria}>
            <thead>
                <tr>
                    {text.currencies.headings.map(heading => <th scope='col' key={heading}>{heading}</th>)}
                </tr>
            </thead>
            <tbody>
                {currencies.map(currency => (
                    <tr key={currency.characterId.toString()}>
                        <th scope='row'>{currency.characterName}</th>
                        <td className='inventory-table__numeric'><Money copper={currency.copper} /></td>
                        <td>{currency.currencies?.length ? currency.currencies.map(entry => format.fill(text.currencies.entry, { name: entry.name ?? format.fill(text.currencies.fallbackName, { id: entry.currencyId }), quantity: qty(entry.quantity) })).join(', ') : text.common.dash}</td>
                        <td><CompletenessChip completeness={currency.completeness} /></td>
                        <td><KnowledgeChip knowledge={currency.knowledge} /></td>
                        <td>{observedLabel(currency.observedAt, format.locale)}</td>
                        <td>{currency.source || text.common.dash}</td>
                    </tr>
                ))}
            </tbody>
        </NativeCardTable>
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
        <Panel title={<ItemLabel itemId={itemId} names={names} fallback={fixtureName} />} aside={<Tag value={format.fill(detail.itemId, { id: itemId })} />}>
            {!fixtureName && <div role='alert'><Message severity='info' live={false} text={names?.has(itemId)
                ? detail.nameObserved
                : detail.notInCatalog} /></div>}
            <div className='inventory-row inventory-row--wide'>
                <div>
                    <h6 className='inventory-subtitle inventory-secondary'>{detail.whereObserved}</h6>
                    {rows.length === 0 && <p className='inventory-body'>{detail.notObserved}</p>}
                    {rows.map(row => (
                        <p key={`${row.characterId}:${row.location}:${row.buyoutCopper ?? ''}:${row.quantity}`} className='inventory-body'>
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
                        </p>
                    ))}
                </div>
                <div>
                    <h6 className='inventory-subtitle inventory-secondary'>{detail.vendorValue}</h6>
                    <p className='inventory-body'><Money copper={first?.vendorSellCopper} /> {first?.vendorSellCopper !== undefined && first?.vendorSellCopper !== null ? detail.fixtureValue : ''}</p>
                </div>
                <div>
                    <h6 className='inventory-subtitle inventory-secondary'>{detail.reagentIn}</h6>
                    <p className='inventory-body'>{usedIn.length > 0 ? usedIn.join(', ') : detail.noRecipe}</p>
                </div>
            </div>
            {total && (
                <p className='inventory-body'>
                    {format.fill(detail.totalObserved, { amount: total.isLowerBound ? format.fill(text.totals.atLeast, { value: observedInStorage }).toLowerCase() : observedInStorage })}
                    {total.staleQuantity > 0 ? format.fill(detail.totalStale, { count: qty(total.staleQuantity) }) : ''}.
                    {total.mailboxAvailableQuantity > 0 ? format.fill(detail.totalMailbox, { count: qty(total.mailboxAvailableQuantity) }) : ''}
                    {total.recoverableListingQuantity > 0 ? format.fill(detail.totalRecoverable, { count: qty(total.recoverableListingQuantity) }) : ''}
                    {total.isLowerBound ? detail.totalLowerBound : ''}
                </p>
            )}
            <ItemCostBasisPanel workspaceId={workspaceId} itemId={itemId} marketKey={market?.key ?? ''} marketLoading={marketLoading} />
            <div><ItemTimelineTrigger workspaceId={workspaceId} itemId={itemId} label={itemName(itemId, names, fixtureName)} /></div>
            <VendorCapturePanel key={`vendor:${itemId}`} workspaceId={workspaceId} itemId={itemId} />
            <ItemMerchantEvidence workspaceId={workspaceId} itemId={itemId} />
            <WhereToGetIt key={`sources:${itemId}`} workspaceId={workspaceId} itemId={itemId} />
            <ReserveEditor key={itemId} workspaceId={workspaceId} itemId={itemId} quantity={total?.reserveQuantity ?? 0} earmark={total?.earmark ?? ''} />
            <DirectTransferPlanner key={`transfer:${itemId}`} workspaceId={workspaceId} itemId={itemId} recipients={recipients} revision={revision} />
            <span className='inventory-caption'>{detail.marketDepth}</span>
        </Panel>
    );
};

const SelectedItem = ({ workspaceId, itemId, names, recipients, revision }: { workspaceId: Guid; itemId: number; names?: ItemNames; recipients: Location[]; revision: string }) => {
    const [offset, setOffset] = useState(0);
    const args = { workspaceId, itemId, offset, limit: pageSize };
    const [result, refresh] = InventoryForWorkspace.use(args);
    useRefreshOn(revision, () => { refresh(args); });
    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
            {result.isReady && result.isSuccess && result.hasData && result.data && <>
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
    const searchId = useId();
    const stateId = useId();
    const explorerText = useTranslation(bagExplorerText);
    const tabs = tabKeys.map(key => ({ key, label: key === 'explore' ? explorerText.tab : text.tabs[key] }));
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
    const showsInventoryControls = tab !== 'vendorRun' && tab !== 'explore';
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

    const data = overview.isReady && overview.hasData ? overview.data : undefined;
    const names = useItemNames(data?.isDemo ? undefined : workspaceId);
    const locations = data?.locations ?? [];
    const ofCharacter = (characterId: { toString(): string }) => !filter.characterId || characterId.toString() === filter.characterId;
    const shownLocations = locations.filter(location => ofCharacter(location.characterId));
    const shownCurrencies = (data?.currencies ?? []).filter(currency => ofCharacter(currency.characterId));
    const unknownForTab = shownLocations.filter(location => location.location === tab && location.knowledge === 'unknown');
    const pageData = page.hasData && page.data?.offset === args.offset ? page.data : undefined;

    const holdings = (
        <QueryState isReady={overview.isReady} isPerforming={overview.isPerforming} hasData={overview.hasData} isAuthorized={overview.isAuthorized} isSuccess={overview.isSuccess}>
            {data && locations.length === 0 && <NoHoldingsYet what='are no holdings' />}
            {data && !(locations.length === 0) && (
                <>
                    <div className='inventory-row'>
                        {data.isDemo && <DemoChip />}
                        <p className='inventory-body inventory-secondary'>{text.view.observedNote}</p>
                    </div>
                    <FixtureNotice version={data.catalogVersion} />
                    {showsInventoryControls && <div className='inventory-form-actions'>
                        <div className='inventory-field inventory-field--grow'>
                            <label className='inventory-field__label' htmlFor={searchId}>{text.view.searchLabel}</label>
                            <TextInput id={searchId} value={search} onChange={setSearch} />
                        </div>
                        <div className='inventory-field inventory-field--select'>
                            <label className='inventory-field__label' id={`${stateId}-label`} htmlFor={stateId}>{text.view.stateLabel}</label>
                            <Dropdown<string | null> id={stateId} aria-labelledby={`${stateId}-label`} placeholder=''
                                value={state} onChange={value => { if (value != null) setState(value); }}
                                options={[
                                    { value: 'any', label: text.view.stateAny },
                                    { value: 'known', label: text.view.stateKnown },
                                    { value: 'stale', label: text.view.stateStale },
                                ]} />
                        </div>
                    </div>}
                    {tab !== 'explore' && <CharacterFilterSelect characters={characters} filter={filter} />}
                    {showsInventoryControls && <AvailabilityPolicyEditor workspaceId={workspaceId} />}
                    <Tabs value={tab} onChange={value => setTab(value as TabKey)} aria-label={text.page.viewsAria}
                        tabs={tabs.map(entry => ({ id: entry.key, label: entry.label, content: entry.key === tab ? <>
                    <InTransitSection tab={tab} workspaceId={workspaceId} names={names} characterId={filter.characterId} search={search} />
                    {(tab === 'mail' || tab === 'auction') && (
                        <div role='alert'>
                            <Message severity='info' live={false} text={(tab === 'mail' ? text.view.mailNotice : text.view.auctionNotice) + text.view.escrowNotice} />
                        </div>
                    )}
                    {(tab === 'bags' || tab === 'bank' || tab === 'equipped' || tab === 'mail' || tab === 'auction') && unknownForTab.length > 0 && (
                        <div role='alert'>
                            <Message severity='warn' live={false}
                                text={format.fill(text.view.unknownFor, { characters: unknownForTab.map(location => location.characterName).join(', '), location: locationLabel(tab).toLowerCase() })} />
                        </div>
                    )}
                    {hasPreferences && <TablePreferenceControls key={tab === 'totals' ? 'totals' : 'holdings'}
                        table={table} headings={tab === 'totals' ? text.totals.headings : text.holdings.headings} />}
                    {hasPage && (
                        <QueryState isReady={page.isReady} isPerforming={page.isPerforming} hasData={page.hasData} isAuthorized={page.isAuthorized} isSuccess={page.isSuccess}>
                            {pageData && showsRows && <>
                                {pageData.rows.length > 0
                                    ? <HoldingsTable scope={`${pageKey}:${args.offset}`} rows={pageData.rows} names={names} selectedItemId={selectedItemId} onSelect={setSelectedItemId} table={table} />
                                    : <p className='inventory-secondary'>{data.hasHoldings ? text.view.noMatches : text.view.noHoldings}</p>}
                            </>}
                            {pageData && tab === 'totals' && <>
                                <p className='inventory-body inventory-secondary'>{text.view.totalsIntro}</p>
                                {filter.characterId && <div role='alert'><Message severity='info' live={false} text={text.view.totalsUnfiltered} /></div>}
                                {pageData.totals.length > 0
                                    ? <TotalsTable totals={pageData.totals} names={names} selectedItemId={selectedItemId} onSelect={setSelectedItemId} table={table} />
                                    : <p className='inventory-secondary'>{text.view.noItems}</p>}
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
                    {tab === 'explore' && <BagExplorer workspaceId={workspaceId} revision={revision} />}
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
                    {selectedItemId !== undefined && (showsRows || tab === 'totals') && (
                        <SelectedItem key={selectedItemId} names={names} recipients={locations.filter(location => location.location === 'bags')} revision={revision} workspaceId={workspaceId} itemId={selectedItemId} />
                    )}
                        </> : null }))} />
                </>
            )}
        </QueryState>
    );
    return <>
        <LiquidationPanel workspaceId={workspaceId} revision={revision} />
        <UnnamedItems inventory={data} workspaceId={workspaceId} revision={revision} characters={characters} />
        {holdings}
        <GuildBankReference workspaceId={workspaceId} names={names} characters={characters} />
        <GuildBankChangesPanel workspaceId={workspaceId} names={names} characters={characters} />
    </>;
};

export const InventoryPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    const { page } = useTranslation(inventoryText);
    return (
        <section className='inventory-stack inventory-stack--page'>
            <h1 className='inventory-page-title'>{page.title}</h1>
            <div className='inventory-row'>
                <AtlasLink to={selected ? `/inventory/storage?workspace=${selected.id}` : '/inventory/storage'}>{page.storage}</AtlasLink>
            </div>
            {selected ? <InventoryView key={selected.id.toString()} workspaceId={selected.id} /> : isLoading ? <p className='inventory-secondary'>{page.loading}</p> : <EmptyState reason='noImport' section='inventory' message={page.noWorkspace} />}
        </section>
    );
};
