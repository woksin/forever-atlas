// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Button, Checkbox, Chip, Paper, Stack, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { ItemLabel, ItemNames, itemName } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import type { Guid } from '@cratis/fundamentals';
import { ScreenerPrice, ScreenerPricesInWorkspace } from '../../Prices/Current/Screener';
import { LootHistoryLink } from '../../../Accounts/Import/LootAddons/Reading/LootAddonPanel';
import { useMarketFormat } from '../../useMarketFormat';
import { wantedText } from '../wantedText';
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

const ObservedAsk = ({ observation, targetCopper }: { observation?: ScreenerPrice; targetCopper?: number }) => {
    const text = useTranslation(wantedText);
    const { format, price } = useMarketFormat();
    const ask = observation?.askCopper;
    return <Stack direction='row' gap={1} flexWrap='wrap' alignItems='center'>
        <Typography variant='body2'>{ask == null ? text.unknownAsk : format.fill(text.ask, { price: price(ask) })}</Typography>
        {observation && <>
            <Typography variant='caption'>{format.fill(text.source, { provider: observation.providerId })}</Typography>
            <FreshnessChip observedAt={observation.observedAt} factType={observation.factType} />
            {observation.isFixture && <FixtureChip />}
        </>}
        {ask != null && targetCopper != null && ask <= targetCopper && <Chip size='small' color='success' label={text.met} />}
    </Stack>;
};

export const WantedMarketRows = ({ workspaceId, marketKey, rows, names, isDemo, busy, received, onEdit, onRemove, selection }: WantedMarketRowsProps) => {
    const text = useTranslation(wantedText);
    const { format, price, relative } = useMarketFormat();
    const [result] = ScreenerPricesInWorkspace.when(!!marketKey).use(marketKey ? { workspaceId, marketKey } : undefined);
    const prices = new Map(result.data.filter(row => row.marketKey === marketKey && row.isFixture === isDemo).map(row => [row.itemId, row]));

    return <Stack spacing={1} aria-label={marketKey ?? text.unknownMarket}>
        <Typography variant='subtitle2'>{marketKey ?? text.unknownMarket}</Typography>
        {rows.map(row => {
            const { itemId, targetCopper, note } = row.wanted;
            return <Paper key={row.id} variant='outlined' sx={{ p: 2 }}>
                <Stack direction={{ xs: 'column', sm: 'row' }} gap={1} justifyContent='space-between'>
                    <Box>
                        <Typography component='h3' variant='subtitle1'>
                            <Checkbox size='small' sx={{ p: 0.25, mr: 0.5 }} disabled={busy} checked={selection.has(row.id)} onChange={() => selection.toggle(row.id)}
                                slotProps={{ input: { 'aria-label': format.fill(text.bulk.select, { item: itemName(itemId, names), owner: row.ownerName ?? text.retired }) } }} />
                            <ItemLabel itemId={itemId} names={names} />
                        </Typography>
                        <Typography variant='body2' color='text.secondary'>{row.ownerName ?? text.retired}</Typography>
                        <Stack direction='row' gap={1} flexWrap='wrap' alignItems='center'>
                            <Typography variant='body2'>{targetCopper == null ? text.noTarget : format.fill(text.targetLine, { price: price(targetCopper) })}</Typography>
                            {received.get(row.wanted.ownerId.toString())?.has(itemId) && <LootHistoryLink workspaceId={row.workspaceId} characterId={row.wanted.ownerId} />}
                            {row.heldObserved && <Chip size='small' label={text.done}
                                title={row.heldObservedAt ? format.fill(text.heldAge, { age: relative(row.heldObservedAt) }) : undefined} />}
                            {!row.ownerIsActive && row.ownerName && <Chip size='small' label={text.retired} />}
                        </Stack>
                        {marketKey ? <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}>
                            <ObservedAsk observation={prices.get(itemId)} targetCopper={targetCopper} />
                        </QueryState> : <ObservedAsk />}
                        {note && <Typography variant='body2' sx={{ overflowWrap: 'anywhere' }}>{note}</Typography>}
                    </Box>
                    <Box>
                        {row.ownerIsActive && <Button onClick={() => onEdit(row)} disabled={busy}>{text.edit}</Button>}
                        <Button onClick={() => onRemove(row)} disabled={busy}>{text.remove}</Button>
                    </Box>
                </Stack>
            </Paper>;
        })}
    </Stack>;
};
