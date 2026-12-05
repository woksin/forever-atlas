// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Alert, Box, Chip, MenuItem, Paper, Tab, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Tabs, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { InventoryForWorkspace, InventoryOverview } from './Holdings/Search/Search';
import { ItemLabel, type ItemNames, useItemNames } from './ItemCatalog/Listing/ItemLabel';
import { WhereToGetIt } from '../Farming/LootLog/Listing/WhereToGetIt';
import { useAccountRevision } from './Holdings/useAccountRevision';
import { DirectTransferPlanner } from './Transfers/Plan/DirectTransferPlanner';
import { AvailabilityPolicyEditor } from './Availability/Policy/AvailabilityPolicyEditor';
import { ReserveEditor } from './Reservations/Reserve/ReserveEditor';
import { RestockSection } from './Restock/RestockSection';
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

type Row = InventoryOverview['rows'][number];
type Total = InventoryOverview['totals'][number];
type Location = InventoryOverview['locations'][number];
type Currency = InventoryOverview['currencies'][number];

const tabs = [
    { key: 'all', label: 'All holdings' },
    { key: 'bags', label: 'Bags' },
    { key: 'bank', label: 'Bank' },
    { key: 'equipped', label: 'Equipped' },
    { key: 'mail', label: 'Mail' },
    { key: 'auction', label: 'Auction listings' },
    { key: 'totals', label: 'Totals and reserves' },
    { key: 'restock', label: 'Restock' },
    { key: 'currencies', label: 'Currencies' },
    { key: 'sources', label: 'Observation state' },
    { key: 'routing', label: 'Mail routing' },
] as const;

type TabKey = typeof tabs[number]['key'];

const locationLabels: Record<string, string> = { bags: 'Bags', bank: 'Bank', mail: 'Mail', auction: 'Auction listings', equipped: 'Equipped' };
const locationLabel = (location: string) => locationLabels[location] ?? location;

const notTransferableReasons: Record<string, string> = {
    equipped: 'No — equipped',
    mail: 'No — in mail, not collected',
    auction: 'No — in an auction listing',
};

const timeLeftLabels: Record<string, string> = {
    short: 'Short (under 30 minutes)',
    medium: 'Medium (under 2 hours)',
    long: 'Long (under 12 hours)',
    veryLong: 'Very long (over 12 hours)',
    ended: 'Past expiry (outcome not observed)',
};

const listingLabel = (row: Row) => row.location !== 'auction'
    ? '—'
    : `${row.buyoutCopper === undefined || row.buyoutCopper === null ? 'Buyout unknown' : `Buyout ${row.buyoutCopper.toLocaleString('en-US')} copper`}, ${row.timeLeft ? timeLeftLabels[row.timeLeft] ?? row.timeLeft : 'time left unknown'}`;

/** Binding as observed per stack. Only bag and bank stacks can carry it; anything not observed stays unknown, never unbound. */
const bindingLabel = (row: Row) => {
    if (row.location !== 'bags' && row.location !== 'bank') return '—';
    const bound = row.boundQuantity ?? 0;
    const unbound = row.unboundQuantity ?? 0;
    const unknown = row.quantity - bound - unbound;
    if (bound === 0 && unbound === 0) return 'Unknown';
    if (bound === row.quantity) return 'Bound';
    if (unbound === row.quantity) return 'Not bound';
    return [bound > 0 && `${bound.toLocaleString('en-US')} bound`, unbound > 0 && `${unbound.toLocaleString('en-US')} not bound`, unknown > 0 && `${unknown.toLocaleString('en-US')} unknown`]
        .filter(Boolean).join(', ');
};

const matches = (text: string, ...values: (string | number | undefined)[]) => {
    const wanted = text.trim().toLowerCase();
    return wanted === '' || values.some(value => value !== undefined && String(value).toLowerCase().includes(wanted));
};

const HoldingsTable = ({ rows, names, selectedItemId, onSelect }: { rows: Row[]; names?: ItemNames; selectedItemId?: number; onSelect: (itemId: number) => void }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Holdings'>
            <TableHead>
                <TableRow>
                    {['Item', 'Item ID', 'Character', 'Location', 'Observed quantity', 'Stacks', 'Binding', 'Transferable', 'Listing', 'State', 'Observed'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {rows.map((row, index) => (
                    <TableRow key={`${row.characterId}:${row.location}:${row.itemId}:${index}`} hover selected={row.itemId === selectedItemId} tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => onSelect(row.itemId)} onKeyDown={event => { if (event.key === 'Enter') onSelect(row.itemId); }}>
                        <TableCell><ItemLabel itemId={row.itemId} names={names} fallback={row.itemName} /></TableCell>
                        <TableCell>{row.itemId}</TableCell>
                        <TableCell>{row.characterName}</TableCell>
                        <TableCell>{locationLabel(row.location)}</TableCell>
                        <TableCell>{row.quantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{row.stacks}</TableCell>
                        <TableCell>{bindingLabel(row)}</TableCell>
                        <TableCell>{row.isTransferable ? 'Yes' : notTransferableReasons[row.location] ?? 'No'}</TableCell>
                        <TableCell>{listingLabel(row)}</TableCell>
                        <TableCell><Box sx={{ display: 'flex', gap: 0.5 }}><KnowledgeChip knowledge={row.knowledge} /><CompletenessChip completeness={row.completeness} /></Box></TableCell>
                        <TableCell>{observedLabel(row.observedAt)}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

const TotalsTable = ({ totals, names, selectedItemId, onSelect }: { totals: Total[]; names?: ItemNames; selectedItemId?: number; onSelect: (itemId: number) => void }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Account totals and reserves'>
            <TableHead>
                <TableRow>
                    {['Item', 'Known', 'Stale', 'Transferable', 'Equipped (not transferable)', 'In mail (not collected)', 'Of which counted: in mailbox (snapshot)', 'In auction listings (not available)', 'Recoverable listings (lower confidence)', 'Reserve', 'Earmarked for', 'Available after reserve', 'Holders'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {totals.map(total => (
                    <TableRow key={total.itemId} hover selected={total.itemId === selectedItemId} tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => onSelect(total.itemId)} onKeyDown={event => { if (event.key === 'Enter') onSelect(total.itemId); }}>
                        <TableCell><ItemLabel itemId={total.itemId} names={names} fallback={total.itemName} /></TableCell>
                        <TableCell>{total.knownQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{total.staleQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{total.isLowerBound ? 'At least ' : ''}{total.transferableQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{total.equippedQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{total.mailQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{total.mailboxAvailableQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{total.listedQuantity.toLocaleString('en-US')}</TableCell>
                        <TableCell>{total.recoverableListingQuantity > 0 ? total.recoverableListingQuantity.toLocaleString('en-US') : '—'}</TableCell>
                        <TableCell>{total.reserveQuantity > 0 ? total.reserveQuantity.toLocaleString('en-US') : '—'}{total.reserveShortfall > 0 && <Chip size='small' color='warning' label={`Short by ${total.reserveShortfall}`} sx={{ ml: 1 }} />}</TableCell>
                        <TableCell>{total.earmark || '—'}</TableCell>
                        <TableCell>{total.isLowerBound ? 'At least ' : ''}{total.availableAfterReserve.toLocaleString('en-US')}</TableCell>
                        <TableCell>{total.holderCount}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

const SourcesTable = ({ locations }: { locations: Location[] }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Observation state per character and location'>
            <TableHead>
                <TableRow>
                    {['Character', 'Location', 'Completeness', 'State', 'Observed', 'Source', 'Distinct items', 'Note'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {locations.map(location => (
                    <TableRow key={`${location.characterId}:${location.location}`}>
                        <TableCell>{location.characterName}</TableCell>
                        <TableCell>{locationLabel(location.location)}</TableCell>
                        <TableCell><CompletenessChip completeness={location.completeness} /></TableCell>
                        <TableCell><KnowledgeChip knowledge={location.knowledge} /></TableCell>
                        <TableCell>{observedLabel(location.observedAt)}</TableCell>
                        <TableCell>{location.source || '—'}</TableCell>
                        <TableCell>{location.knowledge === 'unknown' ? 'Unknown' : location.distinctItems}</TableCell>
                        <TableCell>{location.note || '—'}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

const CurrenciesTable = ({ currencies }: { currencies: Currency[] }) => (
    <TableContainer component={Paper} variant='outlined'>
        <Table size='small' aria-label='Currency per character'>
            <TableHead>
                <TableRow>
                    {['Character', 'Money', 'Other currencies', 'Completeness', 'State', 'Observed', 'Source'].map(heading => <TableCell key={heading}>{heading}</TableCell>)}
                </TableRow>
            </TableHead>
            <TableBody>
                {currencies.map(currency => (
                    <TableRow key={currency.characterId.toString()}>
                        <TableCell>{currency.characterName}</TableCell>
                        <TableCell><Money copper={currency.copper} /></TableCell>
                        <TableCell>{(currency.currencies ?? []).length === 0 ? '—' : currency.currencies.map(entry => `${entry.name ?? `Currency ${entry.currencyId}`}: ${entry.quantity.toLocaleString('en-US')}`).join(', ')}</TableCell>
                        <TableCell><CompletenessChip completeness={currency.completeness} /></TableCell>
                        <TableCell><KnowledgeChip knowledge={currency.knowledge} /></TableCell>
                        <TableCell>{observedLabel(currency.observedAt)}</TableCell>
                        <TableCell>{currency.source || '—'}</TableCell>
                    </TableRow>
                ))}
            </TableBody>
        </Table>
    </TableContainer>
);

const ItemDetail = ({ workspaceId, itemId, names, rows, total, recipients, revision }: { workspaceId: Guid; itemId: number; names?: ItemNames; rows: Row[]; total?: Total; recipients: Location[]; revision: string }) => {
    const first = rows[0];
    const fixtureName = first?.itemName ?? total?.itemName;
    const usedIn = first?.usedInRecipes ?? [];
    return (
        <Panel title={<ItemLabel itemId={itemId} names={names} fallback={fixtureName} />} aside={<Chip size='small' variant='outlined' label={`Item ID ${itemId}`} />}>
            {!fixtureName && <Alert severity='info' variant='outlined'>{names?.has(itemId)
                ? 'Name observed in game. No vendor value or recipe usage from the fixture catalog.'
                : 'This item is not in the fixture catalog, so its name, vendor value and recipe usage are unknown.'}</Alert>}
            <Box sx={{ display: 'flex', gap: 3, flexWrap: 'wrap' }}>
                <Box>
                    <Typography variant='subtitle2' color='text.secondary'>Where it was observed</Typography>
                    {rows.length === 0 && <Typography variant='body2'>Not observed on any character. Only a reserve is recorded.</Typography>}
                    {rows.map(row => (
                        <Typography key={`${row.characterId}:${row.location}:${row.buyoutCopper ?? ''}:${row.quantity}`} variant='body2'>
                            {row.characterName}, {locationLabel(row.location).toLowerCase()}: {row.quantity.toLocaleString('en-US')} — {observedLabel(row.observedAt).toLowerCase()}{row.knowledge === 'stale' ? ' (stale)' : ''}{row.isTransferable ? '' : ` (${(notTransferableReasons[row.location] ?? 'No').replace('No — ', '')}, not transferable)`}{row.location === 'auction' ? `, ${listingLabel(row)}` : ''}
                        </Typography>
                    ))}
                </Box>
                <Box>
                    <Typography variant='subtitle2' color='text.secondary'>Vendor sale value, each</Typography>
                    <Typography variant='body2'><Money copper={first?.vendorSellCopper} /> {first?.vendorSellCopper !== undefined && first?.vendorSellCopper !== null ? '(fixture catalog value)' : ''}</Typography>
                </Box>
                <Box>
                    <Typography variant='subtitle2' color='text.secondary'>Used as a reagent in</Typography>
                    <Typography variant='body2'>{usedIn.length > 0 ? usedIn.join(', ') : 'No recipe in the fixture catalog'}</Typography>
                </Box>
            </Box>
            {total && (
                <Typography variant='body2'>
                    Observed in bags and banks across the workspace: {total.isLowerBound ? 'at least ' : ''}{total.transferableQuantity.toLocaleString('en-US')}
                    {total.staleQuantity > 0 ? `, of which ${total.staleQuantity.toLocaleString('en-US')} stale` : ''}.
                    {total.mailboxAvailableQuantity > 0 ? ` Plus ${total.mailboxAvailableQuantity.toLocaleString('en-US')} in mailbox (snapshot), available to the receiving character.` : ''}
                    {total.recoverableListingQuantity > 0 ? ` ${total.recoverableListingQuantity.toLocaleString('en-US')} more in unsold listings could be recovered, at lower confidence; they are not available.` : ''}
                    {total.isLowerBound ? ' Some bags or banks are unknown or partial, so more may exist.' : ''}
                </Typography>
            )}
            <WhereToGetIt key={`sources:${itemId}`} workspaceId={workspaceId} itemId={itemId} />
            <ReserveEditor key={itemId} workspaceId={workspaceId} itemId={itemId} quantity={total?.reserveQuantity ?? 0} earmark={total?.earmark ?? ''} />
            <DirectTransferPlanner key={`transfer:${itemId}`} workspaceId={workspaceId} itemId={itemId} recipients={recipients} revision={revision} />
            <Typography variant='caption' color='text.secondary'>Market depth is not shown. Workshop production plans also respect this reserve.</Typography>
        </Panel>
    );
};

const InventoryView = ({ workspaceId }: { workspaceId: Guid }) => {
    const [overview, refresh] = InventoryForWorkspace.use({ workspaceId });
    const { revision } = useAccountRevision(workspaceId);
    const [tab, setTab] = useState<TabKey>('all');
    const [search, setSearch] = useState('');
    const [state, setState] = useState('any');
    const [selectedItemId, setSelectedItemId] = useState<number>();
    const characters = useCharacterNames(workspaceId.toString());
    const filter = useCharacterFilter(characters);

    // Imports and reserves arrive live; the overview is computed, so it is asked for again when either changes.
    useRefreshOn(revision, () => { refresh({ workspaceId }); });

    const data = overview.hasData ? overview.data : undefined;
    const names = useItemNames(data?.isDemo ? undefined : workspaceId);
    const rows = useMemo(() => data?.rows ?? [], [data]);
    const totals = useMemo(() => data?.totals ?? [], [data]);
    const locations = data?.locations ?? [];
    const observedItems = useMemo(() => [...new Map(rows.map(row => [row.itemId, { itemId: row.itemId, name: row.itemName }])).values()], [rows]);
    const ofCharacter = (characterId: { toString(): string }) => !filter.characterId || characterId.toString() === filter.characterId;
    const shownLocations = locations.filter(location => ofCharacter(location.characterId));
    const shownCurrencies = (data?.currencies ?? []).filter(currency => ofCharacter(currency.characterId));
    const visibleRows = rows.filter(row =>
        ofCharacter(row.characterId) && (tab === 'all' || row.location === tab) &&
        (state === 'any' || row.knowledge === state) &&
        matches(search, names.get(row.itemId)?.name, row.itemName, row.itemId, row.characterName));
    const visibleTotals = totals.filter(total => matches(search, names.get(total.itemId)?.name, total.itemName, total.itemId));
    const unknownForTab = shownLocations.filter(location => location.location === tab && location.knowledge === 'unknown');

    return (
        <QueryState isPerforming={overview.isPerforming} hasData={overview.hasData} isAuthorized={overview.isAuthorized} isSuccess={overview.isSuccess}>
            {data && locations.length === 0 && <NoHoldingsYet what='are no holdings' />}
            {data && !(locations.length === 0) && (
                <>
                    <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                        {data.isDemo && <DemoChip />}
                        <Typography variant='body2' color='text.secondary'>Quantities are what the addon observed. A location that was never observed is unknown, not empty.</Typography>
                    </Box>
                    <FixtureNotice version={data.catalogVersion} />
                    <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                        <TextField size='small' label='Search item name, item ID or character' value={search} onChange={event => setSearch(event.target.value)} sx={{ flex: '1 1 280px' }} />
                        <TextField size='small' select label='Quantity state' value={state} onChange={event => setState(event.target.value)} sx={{ width: 180 }}>
                            <MenuItem value='any'>Known and stale</MenuItem>
                            <MenuItem value='known'>Known only</MenuItem>
                            <MenuItem value='stale'>Stale only</MenuItem>
                        </TextField>
                    </Box>
                    <CharacterFilterSelect characters={characters} filter={filter} />
                    <AvailabilityPolicyEditor workspaceId={workspaceId} />
                    <Tabs value={tab} onChange={(_, value: TabKey) => setTab(value)} variant='scrollable' aria-label='Inventory views'>
                        {tabs.map(entry => <Tab key={entry.key} value={entry.key} label={entry.label} />)}
                    </Tabs>
                    <InTransitSection tab={tab} workspaceId={workspaceId} names={names} characterId={filter.characterId} search={search} />
                    {(tab === 'mail' || tab === 'auction') && (
                        <Alert severity='info' variant='outlined'>
                            {tab === 'mail'
                                ? 'Mail attachments still have to be collected. A fresh, non-COD mailbox snapshot counts as available to its own character only when the setting below allows it; it is never available to other characters without a transfer step.'
                                : 'Items in your own auction listings are held by the auction house, so they are never available stock. They are counted only as a separate recoverable quantity when the setting below allows it, and no plan uses it. A listing that disappears is not evidence of a sale.'} Auction escrow, account storage and guild storage are not otherwise observed and are never counted.
                        </Alert>
                    )}
                    {(tab === 'bags' || tab === 'bank' || tab === 'equipped' || tab === 'mail' || tab === 'auction') && unknownForTab.length > 0 && (
                        <Alert severity='warning' variant='outlined'>
                            Unknown for {unknownForTab.map(location => location.characterName).join(', ')}: never observed. Their {locationLabel(tab).toLowerCase()} may hold items that are not listed here.
                        </Alert>
                    )}
                    {(tab === 'all' || tab === 'bags' || tab === 'bank' || tab === 'equipped' || tab === 'mail' || tab === 'auction') && (
                        visibleRows.length > 0
                            ? <HoldingsTable rows={visibleRows} names={names} selectedItemId={selectedItemId} onSelect={setSelectedItemId} />
                            : <Typography color='text.secondary'>{rows.length === 0 ? 'No holdings have been observed.' : 'No observed holdings match.'}</Typography>
                    )}
                    {tab === 'totals' && (
                        <>
                            <Typography variant='body2' color='text.secondary'>Each item is counted once, where it was observed. Equipped copies, uncollected mail and own auction listings are listed apart and are not transferable. Select an item to set a reserve.</Typography>
                            {filter.characterId && <Alert severity='info' variant='outlined'>Totals and reserves cover the whole workspace and are not filtered by character.</Alert>}
                            {visibleTotals.length > 0
                                ? <TotalsTable totals={visibleTotals} names={names} selectedItemId={selectedItemId} onSelect={setSelectedItemId} />
                                : <Typography color='text.secondary'>No items match.</Typography>}
                        </>
                    )}
                    {tab === 'restock' && <RestockSection workspaceId={workspaceId} names={names} observedItems={observedItems} characters={characters} characterId={filter.characterId} />}
                    {tab === 'currencies' && <CurrenciesTable currencies={shownCurrencies} />}
                    {tab === 'sources' && <SourcesTable locations={shownLocations} />}
                    {tab === 'routing' && <MailRoutingSection workspaceId={workspaceId} characters={characters} names={names} />}
                    {selectedItemId !== undefined && tab !== 'currencies' && tab !== 'sources' && tab !== 'restock' && tab !== 'routing' && (
                        <ItemDetail names={names} recipients={locations.filter(location => location.location === 'bags')} revision={revision} workspaceId={workspaceId} itemId={selectedItemId} rows={rows.filter(row => row.itemId === selectedItemId)} total={totals.find(total => total.itemId === selectedItemId)} />
                    )}
                </>
            )}
        </QueryState>
    );
};

export const InventoryPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>Inventory</Typography>
            {selected ? <InventoryView key={selected.id.toString()} workspaceId={selected.id} /> : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'No workspace yet.'}</Typography>}
        </Box>
    );
};
