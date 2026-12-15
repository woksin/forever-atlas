// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Button, Checkbox } from '@cratis/components/Common';
import { Tag } from '@cratis/components/Display';
import { QueryState } from '../../../Design/QueryState';
import { ItemLabel, ItemNames, itemName } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import type { Guid } from '@cratis/fundamentals';
import { ScreenerPrice, ScreenerPricesInWorkspace } from '../../Prices/Current/Screener';
import { LootHistoryLink } from '../../../Accounts/Import/LootAddons/Reading/LootAddonPanel';
import { useMarketFormat } from '../../useMarketFormat';
import { wantedText } from '../wantedText';
import { absenceEvidence } from '../lastSeen';
import '../Watchlist.css';
import { WantedItemStatus } from './ListingWantedItems';

interface WantedMarketRowsProps {
    workspaceId: Guid;
    marketKey?: string;
    rows: WantedItemStatus[];
    names: ItemNames;
    isDemo: boolean;
    busy: boolean;
    received: ReadonlyMap<string, ReadonlySet<number>>;
    onEdit: (row: WantedItemStatus) => void;
    onRemove: (row: WantedItemStatus) => void;
    /** The entries ticked for a bulk change. Every entry is the player's own; observed prices and holdings are not rows. */
    selection: { has: (id: string) => boolean; toggle: (id: string) => void };
}

const ObservedAsk = ({ observation, targetCopper, marketKnown = true }: { observation?: ScreenerPrice; targetCopper?: number; marketKnown?: boolean }) => {
    const text = useTranslation(wantedText);
    const { format, price, dateTime } = useMarketFormat();
    const ask = observation?.askCopper;
    const evidence = marketKnown ? absenceEvidence(observation) : { kind: 'listed' as const };
    const absence = evidence.kind === 'never' ? text.neverSeen
        : evidence.kind === 'absent' ? (evidence.lastSeen
            ? format.fill(text.notListedLastSeen, { time: dateTime(evidence.scannedAt), date: dateTime(evidence.lastSeen.at), price: price(evidence.lastSeen.copper) })
            : format.fill(text.notListed, { time: dateTime(evidence.scannedAt) }))
            : undefined;
    return <div className='watchlist-inline'>
        <span>{absence ?? (ask == null ? text.unknownAsk : format.fill(text.ask, { price: price(ask) }))}</span>
        {observation && <>
            <small>{format.fill(text.source, { provider: observation.providerId })}</small>
            <FreshnessChip observedAt={observation.observedAt} factType={observation.factType} />
            {observation.isFixture && <FixtureChip />}
        </>}
        {ask != null && targetCopper != null && ask <= targetCopper && <Tag severity='success' value={text.met} />}
    </div>;
};

export const WantedMarketRows = ({ workspaceId, marketKey, rows, names, isDemo, busy, received, onEdit, onRemove, selection }: WantedMarketRowsProps) => {
    const text = useTranslation(wantedText);
    const { format, price, relative } = useMarketFormat();
    const [result] = ScreenerPricesInWorkspace.when(!!marketKey).use(marketKey ? { workspaceId, marketKey } : undefined);
    const prices = new Map(result.data.filter(row => row.marketKey === marketKey && row.isFixture === isDemo).map(row => [row.itemId, row]));

    return <div className='watchlist-stack' role='group' aria-label={marketKey ?? text.unknownMarket}>
        <h3 className='watchlist-card__market'>{marketKey ?? text.unknownMarket}</h3>
        {rows.map(row => {
            const { itemId, targetCopper, note } = row.wanted;
            return <div key={row.id} className='watchlist-card'>
                <div className='watchlist-card__body'>
                    <h4 className='watchlist-card__title'>
                        <Checkbox disabled={busy} checked={selection.has(row.id)} onChange={() => selection.toggle(row.id)}
                            aria-label={format.fill(text.bulk.select, { item: itemName(itemId, names), owner: row.ownerName ?? text.retired })} />
                        <ItemLabel itemId={itemId} names={names} />
                    </h4>
                    <span className='watchlist-hint'>{row.ownerName ?? text.retired}</span>
                    <div className='watchlist-inline'>
                        <span>{targetCopper == null ? text.noTarget : format.fill(text.targetLine, { price: price(targetCopper) })}</span>
                        {received.get(row.wanted.ownerId.toString())?.has(itemId) && <LootHistoryLink workspaceId={row.workspaceId} characterId={row.wanted.ownerId} />}
                        {row.heldObserved && <span title={row.heldObservedAt ? format.fill(text.heldAge, { age: relative(row.heldObservedAt) }) : undefined}><Tag severity='secondary' value={text.done} /></span>}
                        {!row.ownerIsActive && row.ownerName && <Tag severity='secondary' value={text.retired} />}
                    </div>
                    {marketKey ? <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                        <ObservedAsk observation={prices.get(itemId)} targetCopper={targetCopper} />
                    </QueryState> : <ObservedAsk marketKnown={false} />}
                    {note && <span className='watchlist-card__note'>{note}</span>}
                </div>
                <div className='watchlist-card__actions'>
                    {row.ownerIsActive && <Button variant='ghost' onClick={() => onEdit(row)} disabled={busy}>{text.edit}</Button>}
                    <Button variant='ghost' onClick={() => onRemove(row)} disabled={busy}>{text.remove}</Button>
                </div>
            </div>;
        })}
    </div>;
};
