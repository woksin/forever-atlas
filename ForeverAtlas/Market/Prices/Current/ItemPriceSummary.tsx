// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ReactNode } from 'react';
import { Box, Paper, Typography } from '@mui/material';
import { ItemPrice, PriceForItem } from './Current';
import { AlertChip } from './AlertChip';
import { QueryState } from '../../../Design/QueryState';
import type { Guid } from '@cratis/fundamentals';
import { isItemIdLabel, ItemLabel, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ConfidenceChip, FixtureChip, FreshnessChip } from '../../MarketChips';
import { WatchedItem } from '../../WatchedItem';
import { WhereToGetIt } from '../../../Farming/LootLog/Listing/WhereToGetIt';
import { categoryLabel, formatDateTime, formatPercent, formatPrice, formatQuantity } from '../../marketFormat';

export interface ItemPriceSummaryProps {
    marketKey: string;
    itemId: number;
    itemWorkspaceId?: Guid;
    watched?: WatchedItem;
    /** Controls rendered beside the title, such as the watch toggle. */
    actions?: ReactNode;
    /** The latest observation time and scoped price for dependent views. */
    children?: (observedAt: Date, price: ItemPrice) => ReactNode;
}

const Metric = ({ label, value, hint }: { label: string; value: ReactNode; hint: string }) => (
    <Paper variant='outlined' sx={{ p: 1.5, flex: '1 1 150px', minWidth: 150 }}>
        <Typography variant='caption' color='text.secondary' component='div'>{label}</Typography>
        <Typography variant='h6' component='div' sx={{ fontVariantNumeric: 'tabular-nums' }}>{value}</Typography>
        <Typography variant='caption' color='text.secondary' component='div'>{hint}</Typography>
    </Paper>
);

/** Live current price of one item in one market scope, with the method and evidence behind each number. */
export const ItemPriceSummary = ({ marketKey, itemId, watched, actions, children, itemWorkspaceId }: ItemPriceSummaryProps) => {
    const [result] = PriceForItem.when(!!marketKey && itemId > 0).use({ marketKey, itemId });
    const names = useItemNames(itemWorkspaceId);
    const price = result.data.find(price => price.marketKey === marketKey && price.itemId === itemId);

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!price} emptyMessage='This item was never observed in this market.'>
            {price && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5, flexWrap: 'wrap' }}>
                        <Typography variant='h1' component='h1'>{!price.isFixture && isItemIdLabel(itemId, price.itemName)
                            ? <ItemLabel itemId={itemId} names={names} fallback={price.itemName} />
                            : price.itemName}</Typography>
                        {price.isFixture && <FixtureChip />}
                        <FreshnessChip observedAt={price.observedAt} factType={price.factType} />
                        <ConfidenceChip confidence={price.confidence} />
                        <AlertChip askCopper={price.askCopper} watched={watched} />
                        {actions}
                    </Box>
                    <Typography variant='body2' color='text.secondary'>
                        {categoryLabel(price.category)} · item #{price.itemId} · market {price.marketKey} · source {price.providerId} ({price.factType}) · observed {formatDateTime(price.observedAt)} · retrieved {formatDateTime(price.retrievedAt)}
                    </Typography>
                    <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                        <Metric label='Ask' value={price.askCopper == null ? 'None listed' : formatPrice(price.askCopper)} hint='Lowest listed unit price' />
                        <Metric label='Reference' value={formatPrice(price.referenceCopper)} hint={`7-day median of snapshot medians · ${price.sampleCount} priced snapshots`} />
                        <Metric label='Near ask' value={formatQuantity(price.depthNearAskQuantity)} hint='Units within 5% above the ask' />
                        <Metric label='Listed' value={formatQuantity(price.availableQuantity)} hint={`${formatQuantity(price.listings)} listings`} />
                        <Metric label='Spread' value={formatPrice(price.spreadCopper)} hint='Snapshot median minus ask' />
                        <Metric label='24h / 7d' value={`${formatPercent(price.change24hPercent)} / ${formatPercent(price.change7dPercent)}`} hint='Change of the snapshot median' />
                        <Metric label='Volatility' value={price.volatilityPercent == null ? '—' : `${price.volatilityPercent.toFixed(1)}%`} hint='Robust, per snapshot, 7 days' />
                    </Box>
                    <Typography variant='caption' color='text.secondary'>
                        A dash means the value is unknown: the source did not report it or too little was observed. Listed prices are asks, not completed sales.
                    </Typography>
                    {itemWorkspaceId && <WhereToGetIt key={itemId} workspaceId={itemWorkspaceId} itemId={itemId} />}
                    {children?.(price.observedAt, price)}
                </Box>
            )}
        </QueryState>
    );
};
