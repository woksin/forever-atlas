// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { QueryResult } from '@cratis/arc/queries';
import type { ArcClientFactory } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { ReputationStanding } from '../../Accounts/Import/ReputationStanding';
import { SectionCompleteness } from '../../Accounts/Import/SectionCompleteness';
import { CurrencyBalancesOnCharacter } from '../../Characters/Roster/Detail';
import { CharactersInWorkspace, type CharacterDirectoryEntry } from '../../Characters/Roster/Directory';
import { InventoryForWorkspace, type InventoryOverview, type InventoryRow } from '../../Inventory/Holdings/Search';
import { MatrixForWorkspace } from '../../Professions/Matrix/Overview';
import { ReputationStateForCharacter, type ReputationState } from '../../Progression/Reputation/Progress';
import type { HoldingsDataset, HoldingsRow } from './holdingsCsv';

const itemPageSize = 200;
const itemLocations = new Set(['bags', 'bank', 'mail', 'auction']);

const read = async <T>(request: Promise<QueryResult<T>>, signal: AbortSignal): Promise<T> => {
    const result = await request;
    signal.throwIfAborted();
    if (!result.isReady || !result.isSuccess || !result.isAuthorized) throw new Error('Holdings query failed');
    return result.data;
};

const identityOf = ({ id, name }: CharacterDirectoryEntry) => ({ characterId: id.toString(), character: name });

const known = (value?: string | null) => value?.toLowerCase() === 'unknown' ? undefined : value;

const rosterRow = (entry: CharacterDirectoryEntry): HoldingsRow => ({
    ...identityOf(entry),
    class: known(entry.class), race: known(entry.race), level: entry.level, faction: known(entry.faction),
    region: known(entry.region), ruleset: known(entry.ruleset),
    source: 'imported', observedAt: entry.lastObservedAt,
});

const observationKey = ({ characterId, location, observedAt }: Pick<InventoryRow, 'characterId' | 'location' | 'observedAt'>) =>
    `${characterId}:${location}:${observedAt?.getTime() ?? ''}`;

const itemRow = (entry: InventoryRow, sources: ReadonlyMap<string, string | undefined>): HoldingsRow => ({
    characterId: entry.characterId.toString(), character: entry.characterName, location: entry.location,
    itemId: entry.itemId, itemName: entry.itemName, quantity: entry.quantity, observedAt: entry.observedAt,
    source: sources.get(observationKey(entry)),
});

const liveInventory = (page: InventoryOverview | null): InventoryOverview => {
    if (!page || page.isDemo) throw new Error('Inventory unavailable for export');
    return page;
};

const expectedTotal = (page: InventoryOverview, offset: number, initialTotal: number | undefined) => {
    if (initialTotal !== undefined && page.totalRowCount !== initialTotal) throw new Error('Inventory changed during export');
    if (!page.rows.length && offset < page.totalRowCount) throw new Error('Incomplete inventory page');
    return page.totalRowCount;
};

const readItems = async (clients: ArcClientFactory, workspaceId: Guid, owned: ReadonlySet<string>, signal: AbortSignal) => {
    const query = clients.create(InventoryForWorkspace);
    const summary = liveInventory(await read(query.perform({ workspaceId, view: 'summary', offset: 0, limit: 1 }), signal));
    const sources = new Map(summary.locations.map(entry => [observationKey(entry), entry.source]));
    const rows: HoldingsRow[] = [];
    const args = { workspaceId, orderBy: 'itemId', limit: itemPageSize };
    let offset = 0;
    let total: number | undefined;
    do {
        const page = liveInventory(await read(query.perform({ ...args, offset }), signal));
        total = expectedTotal(page, offset, total);
        const items = page.rows.filter(entry => owned.has(entry.characterId.toString()) && itemLocations.has(entry.location));
        for (const item of items) rows.push(itemRow(item, sources));
        offset += page.rows.length;
    } while (offset < total);
    return rows;
};

const readCurrencies = async (clients: ArcClientFactory, workspaceId: Guid, roster: readonly CharacterDirectoryEntry[], signal: AbortSignal) => {
    const query = clients.create(CurrencyBalancesOnCharacter);
    const rows: HoldingsRow[] = [];
    for (const entry of roster) {
        const owner = identityOf(entry);
        rows.push({
            ...owner, currencyName: 'Gold', unit: 'copper',
            quantity: entry.currencyCompleteness === SectionCompleteness.unknown ? undefined : entry.currencyCopper,
            source: entry.currencySource, observedAt: entry.currencyObservedAt,
        });
        const snapshot = await read(query.perform({ workspaceId, id: entry.id }), signal);
        if (!snapshot || snapshot.completeness === SectionCompleteness.unknown) continue;
        rows.push(...(snapshot.balances ?? []).map(balance => ({
            ...owner, currencyId: balance.currencyId, currencyName: balance.name, unit: 'count', quantity: balance.quantity,
            maximum: balance.maxQuantity, source: snapshot.source, observedAt: snapshot.observedAt,
        })));
    }
    return rows;
};

const readProfessions = async (clients: ArcClientFactory, workspaceId: Guid, owned: ReadonlySet<string>, signal: AbortSignal) => {
    const matrix = await read(clients.create(MatrixForWorkspace).perform({ workspaceId }), signal);
    if (!matrix || matrix.isDemo) throw new Error('Professions unavailable for export');
    return matrix.characters.filter(entry => owned.has(entry.characterId.toString())).flatMap(entry => entry.professions.map(profession => ({
        characterId: entry.characterId.toString(), character: entry.characterName, profession: profession.professionKey,
        skill: profession.isSkillKnown ? profession.skill : undefined, maxSkill: profession.maxSkill,
        source: profession.source, observedAt: profession.recordedAt,
    })));
};

const standingName = (value?: ReputationStanding | null) => value ? ReputationStanding[value] : undefined;

const reputationRows = (entry: CharacterDirectoryEntry, state: ReputationState): HoldingsRow[] => {
    const evidence = { ...identityOf(entry), source: 'imported', observedAt: state.observedAt };
    const observed = (state.standings ?? []).filter(row => !row.isHeader);
    const factions = new Map(state.factions.map(row => [row.factionId, row]));
    const namedRows = observed.map(row => {
        const faction = row.factionId == null ? undefined : factions.get(row.factionId);
        if (row.factionId != null) factions.delete(row.factionId);
        return {
            ...evidence, factionId: row.factionId, factionName: row.name,
            standing: standingName(row.standingId) ?? standingName(faction?.standing),
            value: row.barValue ?? faction?.value, maximum: row.barMax ?? faction?.max,
        };
    });
    const legacyRows = Array.from(factions.values(), row => ({
        ...evidence, factionId: row.factionId,
        standing: standingName(row.standing), value: row.value, maximum: row.max,
    }));
    return [...namedRows, ...legacyRows];
};

const readReputation = async (clients: ArcClientFactory, roster: readonly CharacterDirectoryEntry[], signal: AbortSignal) => {
    const query = clients.create(ReputationStateForCharacter);
    const rows: HoldingsRow[] = [];
    // The query takes only a character ID. Derive it from the selected workspace roster, never from UI input.
    for (const entry of roster) {
        const states = await read(query.perform({ characterId: entry.id }), signal);
        const state = states.find(row => row.id.toString() === entry.id.toString());
        if (state && state.completeness !== SectionCompleteness.unknown) rows.push(...reputationRows(entry, state));
    }
    return rows;
};

const isCurrentCharacterIn = (workspaceId: Guid) => (entry: CharacterDirectoryEntry) =>
    entry.workspaceId.toString() === workspaceId.toString() && !entry.isDemo && !entry.retiredAt && !entry.isLinkedAlias;

export const readHoldingsRows = async (clients: ArcClientFactory, workspaceId: Guid, dataset: HoldingsDataset, signal: AbortSignal): Promise<HoldingsRow[]> => {
    const characters = await read(clients.create(CharactersInWorkspace).perform({ workspaceId }), signal);
    const roster = characters.filter(isCurrentCharacterIn(workspaceId));
    const owned = new Set(roster.map(entry => entry.id.toString()));
    switch (dataset) {
        case 'roster': return roster.map(rosterRow);
        case 'items': return readItems(clients, workspaceId, owned, signal);
        case 'currencies': return readCurrencies(clients, workspaceId, roster, signal);
        case 'professions': return readProfessions(clients, workspaceId, owned, signal);
        case 'reputation': return readReputation(clients, roster, signal);
    }
};
