// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { priceDepthText } from '../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Chip, Tooltip, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../Design/QueryState';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useWatchlist } from '../Watchlist/Listing/useWatchlist';
import { WatchToggle } from '../Watchlist/WatchToggle';
import { dealLabel, dealText } from './dealText';
import { DealWatchPanel } from './Watching/DealWatchPanel';
import { SetDealItemExclusion } from './Excluding/Excluding';
import { DealsInMarket, MarketDeals } from './Finding/Finding';
import { DealsTable } from './Finding/DealsTable';
import { DealSettings } from './Preferences/DealSettings';
import { VendorCapturePanel } from '../Selling/VendorCaptures/VendorCapturePanel';
import { DealPreferencesForWorkspace } from './Preferences/Preferences';

const ScanSummary = ({ found }: { found: MarketDeals }) => {
    const { panel } = useTranslation(dealText);
    const format = useMessageFormat();
    return <Typography variant='body2' color='text.secondary'>
        {format.fill(panel.summary, { time: format.instant(found.computedAt), count: found.scannedItems })}{' '}
        {format.fill(panel.stale, { hours: found.thresholds.maxScanAgeHours, count: found.staleItems })}{' '}
        {found.thresholds.showStale ? panel.staleShown : panel.staleHidden}{' '}
        {found.cutBasisPoints == null ? panel.withoutCut : format.fill(panel.withCut, { percent: format.number(found.cutBasisPoints / 100, 2) })}
        {found.hiddenDeals > 0 && <> {format.fill(panel.limit, { count: found.hiddenDeals })}</>}
    </Typography>;
};

/**
 * Price gaps the player's own imported scans show in one market: below vendor, below typical and craft spreads.
 * The list is computed when asked for and is a set of candidates to check in game, never a promise.
 */
export const DealsPanel = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const { panel, kinds: kindLabels, notes } = useTranslation(dealText);
    const format = useMessageFormat();
    const request = { workspaceId, marketKey };
    const [result, refresh] = DealsInMarket.use(request);
    const [settings] = DealPreferencesForWorkspace.use({ workspaceId });
    const preferences = settings.data?.[0];
    const watched = new Set(useWatchlist(workspaceId.toString(), marketKey).map(item => item.itemId));
    const [exclude] = SetDealItemExclusion.use();
    const { busy, errors, run } = useCommandRunner(panel.excludeFailure);
    // Saved thresholds and exclusions arrive through the live preference query; the computed list follows them.
    useRefreshOn(JSON.stringify(preferences ?? null), () => { refresh(request); });

    const depth = useTranslation(priceDepthText);
    const found = result.data;
    const deals = found?.deals ?? [];
    const kinds = found?.kinds ?? [];
    const excludeItem = (itemId: number) => run(() => {
        exclude.workspaceId = workspaceId;
        exclude.itemId = itemId;
        exclude.excluded = true;
        return exclude.execute();
    });

    return <Box sx={{ display: 'grid', gap: 2 }}>
        <Typography variant='h2'>{panel.title}</Typography>
        <Alert severity='info'>{panel.explanation}</Alert>
        {!!found?.warmingUpItems && <Typography variant='body2'>{format.fill(depth.warmingItems, { count: found.warmingUpItems })}</Typography>}
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
            {kinds.map(kind => {
                const label = dealLabel(kindLabels, kind.kind);
                const status = !kind.computed ? panel.unavailable : kind.included ? kind.count : panel.off;
                const note = kind.note ? dealLabel(notes, kind.note) : kind.included ? panel.included : panel.switchedOff;
                return <Tooltip key={kind.kind} title={note}>
                    <Chip size='small' variant={kind.included && kind.computed ? 'filled' : 'outlined'}
                        label={format.fill(panel.kindStatus, { kind: label, status })} />
                </Tooltip>;
            })}
            <Box sx={{ flex: 1 }} />
            <Button disabled={result.isPerforming} onClick={() => refresh(request)}>{panel.refresh}</Button>
        </Box>
        {found?.thresholds && (
            <ScanSummary found={found} />
        )}
        {kinds.map(kind => kind.note && (
            <Typography key={kind.kind} variant='body2' color='text.secondary'>
                {format.fill(panel.kindStatus, { kind: dealLabel(kindLabels, kind.kind), status: dealLabel(notes, kind.note) })}
            </Typography>
        ))}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        <QueryState {...result} isEmpty={result.hasData && deals.length === 0}
            emptyMessage={panel.empty}>
            <DealsTable workspaceId={workspaceId} deals={deals} renderActions={deal => <>
                <WatchToggle workspaceId={workspaceId.toString()} marketKey={marketKey} itemId={deal.itemId} itemName={deal.itemName} isWatched={watched.has(deal.itemId)} />
                <Button size='small' color='inherit' disabled={busy} onClick={() => excludeItem(deal.itemId)} aria-label={format.fill(panel.excludeItem, { item: deal.itemName })}>
                    {panel.exclude}
                </Button>
            </>} />
        </QueryState>
        <DealWatchPanel key={`${workspaceId}:${marketKey}`} workspaceId={workspaceId} marketKey={marketKey} />
        <VendorCapturePanel key={marketKey} workspaceId={workspaceId} marketKey={marketKey} />
        <QueryState {...settings}>
            {settings.isSuccess && <DealSettings workspaceId={workspaceId} preferences={preferences} />}
        </QueryState>
    </Box>;
};
