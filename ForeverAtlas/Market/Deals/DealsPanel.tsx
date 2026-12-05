// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Button, Chip, Tooltip, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../Design/QueryState';
import { useCommandRunner } from '../../Design/useCommandRunner';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { formatDateTime } from '../marketFormat';
import { useWatchlist } from '../Watchlist/Listing/useWatchlist';
import { WatchToggle } from '../Watchlist/WatchToggle';
import { kindLabel } from './dealText';
import { SetDealItemExclusion } from './Excluding/Excluding';
import { DealsInMarket } from './Finding/Finding';
import { DealsTable } from './Finding/DealsTable';
import { DealSettings } from './Preferences/DealSettings';
import { DealPreferencesForWorkspace } from './Preferences/Preferences';

/**
 * Price gaps the player's own imported scans show in one market: below vendor, below typical and craft spreads.
 * The list is computed when asked for and is a set of candidates to check in game, never a promise.
 */
export const DealsPanel = ({ workspaceId, marketKey }: { workspaceId: Guid; marketKey: string }) => {
    const request = { workspaceId, marketKey };
    const [result, refresh] = DealsInMarket.use(request);
    const [settings] = DealPreferencesForWorkspace.use({ workspaceId });
    const preferences = settings.data[0];
    const watched = new Set(useWatchlist(workspaceId.toString(), marketKey).map(item => item.itemId));
    const [exclude] = SetDealItemExclusion.use();
    const { busy, errors, run } = useCommandRunner('Could not exclude the item.');
    // Saved thresholds and exclusions arrive through the live preference query; the computed list follows them.
    useRefreshOn(JSON.stringify(preferences ?? null), () => { refresh(request); });

    const found = result.data;
    const deals = found?.deals ?? [];
    const kinds = found?.kinds ?? [];
    const thresholds = found?.thresholds;
    const excludeItem = (itemId: number) => run(() => {
        exclude.workspaceId = workspaceId;
        exclude.itemId = itemId;
        exclude.excluded = true;
        return exclude.execute();
    });

    return <Box sx={{ display: 'grid', gap: 2 }}>
        <Typography variant='h2'>Deals</Typography>
        <Alert severity='info'>
            Deals are price gaps observed in the scans you imported yourself. No third-party price source is used. Nothing here is guaranteed:
            a listing may already be gone, and a typical price is a median of asks, not of sales. Check each one in game before you buy.
        </Alert>
        <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
            {kinds.map(kind => (
                <Tooltip key={kind.kind} title={kind.note ?? (kind.included ? 'Included by your deal settings.' : 'Switched off in your deal settings.')}>
                    <Chip size='small' variant={kind.included && kind.computed ? 'filled' : 'outlined'}
                        label={`${kindLabel(kind.kind)}: ${!kind.computed ? 'not computed' : kind.included ? kind.count : 'off'}`} />
                </Tooltip>
            ))}
            <Box sx={{ flex: 1 }} />
            <Button disabled={result.isPerforming} onClick={() => refresh(request)}>Refresh deals</Button>
        </Box>
        {found && (
            <Typography variant='body2' color='text.secondary'>
                Computed {formatDateTime(found.computedAt)} from {found.scannedItems} items with an ask in your scans.
                {' '}{found.staleItems} of them have a scan older than {thresholds?.maxScanAgeHours} hours or an inferred scan date;
                {thresholds?.showStale ? ' their deals are listed and marked stale.' : ' they are left out.'}
                {found.cutBasisPoints == null
                    ? ' No auction-house cut is recorded for this market, so none is subtracted.'
                    : ` Recorded auction-house cut: ${(found.cutBasisPoints / 100).toFixed(2)}%.`}
                {found.hiddenDeals > 0 && ` ${found.hiddenDeals} more deals are not listed; raise the minimum gap to narrow the list.`}
            </Typography>
        )}
        {kinds.filter(kind => kind.note).map(kind => (
            <Typography key={kind.kind} variant='body2' color='text.secondary'>{kindLabel(kind.kind)}: {kind.note}</Typography>
        ))}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
        <QueryState {...result} isEmpty={result.hasData && deals.length === 0}
            emptyMessage='No deals in your scans match the current settings. Import a newer scan from the Sources tab, or adjust the deal settings.'>
            <DealsTable deals={deals} renderActions={deal => <>
                <WatchToggle workspaceId={workspaceId.toString()} marketKey={marketKey} itemId={deal.itemId} itemName={deal.itemName} isWatched={watched.has(deal.itemId)} />
                <Button size='small' color='inherit' disabled={busy} onClick={() => excludeItem(deal.itemId)} aria-label={`Exclude ${deal.itemName} from deals`}>
                    Exclude
                </Button>
            </>} />
        </QueryState>
        <QueryState {...settings}>
            {settings.isSuccess && <DealSettings workspaceId={workspaceId} preferences={preferences} />}
        </QueryState>
    </Box>;
};
