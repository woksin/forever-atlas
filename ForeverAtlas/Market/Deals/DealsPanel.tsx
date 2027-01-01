// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { priceDepthText } from '../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Tooltip } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useState } from 'react';
import { FoldedSection } from '../../Design/FoldedSection';
import { useScrollToAnchor } from '../../Design/useScrollToAnchor';
import { QueryState } from '../../Design/QueryState';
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
import { DealsPanelViewModel } from './DealsPanelViewModel';
import { VendorCapturePanel } from '../Selling/VendorCaptures/VendorCapturePanel';
import { DealPreferencesForWorkspace } from './Preferences/Preferences';
import './deals.css';

const ScanSummary = ({ found }: { found: MarketDeals }) => {
    const { panel } = useTranslation(dealText);
    const format = useMessageFormat();
    return <p className='deals-text deals-muted'>
        {format.fill(panel.summary, { time: format.instant(found.computedAt), count: found.scannedItems })}{' '}
        {format.fill(panel.stale, { hours: found.thresholds.maxScanAgeHours, count: found.staleItems })}{' '}
        {found.thresholds.showStale ? panel.staleShown : panel.staleHidden}{' '}
        {found.cutBasisPoints == null ? panel.withoutCut : format.fill(panel.withCut, { percent: format.number(found.cutBasisPoints / 100, 2) })}
        {found.hiddenDeals > 0 && <> {format.fill(panel.limit, { count: found.hiddenDeals })}</>}
    </p>;
};

/**
 * Price gaps the player's own imported scans show in one market: below vendor, below typical and craft spreads.
 * The list is computed when asked for and is a set of candidates to check in game, never a promise.
 */
export const DealsPanel = withViewModel<DealsPanelViewModel, { workspaceId: Guid; marketKey: string }>(DealsPanelViewModel, ({ viewModel, props: { workspaceId, marketKey } }) => {
    useScrollToAnchor();
    const [introChoice, setIntroChoice] = useState<boolean>();
    const { panel, kinds: kindLabels, notes } = useTranslation(dealText);
    const format = useMessageFormat();
    const request = { workspaceId, marketKey };
    const [result, refresh] = DealsInMarket.use(request);
    const [settings] = DealPreferencesForWorkspace.use({ workspaceId });
    const preferences = settings.data?.[0];
    const watched = new Set(useWatchlist(workspaceId.toString(), marketKey).map(item => item.itemId));
    const [exclude] = SetDealItemExclusion.use();
    const { errors } = viewModel.command;
    const busy = viewModel.busy;
    // Saved thresholds and exclusions arrive through the live preference query; the computed list follows them.
    useRefreshOn(JSON.stringify(preferences ?? null), () => { refresh(request); });

    const depth = useTranslation(priceDepthText);
    const found = result.isReady && result.hasData ? result.data : undefined;
    const deals = found?.deals ?? [];
    const kinds = found?.kinds ?? [];
    const excludeItem = (itemId: number) => viewModel.exclude(exclude, workspaceId, itemId, panel.excludeFailure);

    return <div className='deals-section'>
        <h2 className='deals-heading deals-heading--2'>{panel.title}</h2>
        <div role='alert'><Message severity='info' text={panel.intro} live={false} /></div>
        {!!found?.warmingUpItems && <p className='deals-text'>{format.fill(depth.warmingItems, { count: found.warmingUpItems })}</p>}
        <div className='deals-row'>
            {kinds.map(kind => {
                const label = dealLabel(kindLabels, kind.kind);
                const status = !kind.computed ? panel.unavailable : kind.included ? kind.count : panel.off;
                const note = kind.note ? dealLabel(notes, kind.note) : kind.included ? panel.included : panel.switchedOff;
                return <Tooltip key={kind.kind} content={note}>
                    <span><Tag severity={kind.included && kind.computed ? 'info' : 'secondary'}
                        value={format.fill(panel.kindStatus, { kind: label, status })} /></span>
                </Tooltip>;
            })}
            <div className='deals-grow' />
            <Button disabled={result.isPerforming} onClick={() => refresh(request)}>{panel.refresh}</Button>
        </div>
        <FoldedSection level='h3' title={panel.calculation} titleId='deal-calculation' choice={introChoice} onChoose={setIntroChoice}>
            <p className='deals-text'>{panel.explanation}</p>
            {found?.thresholds && <ScanSummary found={found} />}
            {kinds.map(kind => kind.note && (
                <p key={kind.kind} className='deals-text deals-muted'>
                    {format.fill(panel.kindStatus, { kind: dealLabel(kindLabels, kind.kind), status: dealLabel(notes, kind.note) })}
                </p>
            ))}
        </FoldedSection>
        {found?.thresholds && !found.thresholds.showStale && found.staleItems > 0 && <p className='deals-text deals-muted'>
            {format.fill(panel.stale, { hours: found.thresholds.maxScanAgeHours, count: found.staleItems })} {panel.staleHidden}
        </p>}
        {errors.map(error => <Message key={error} severity='error' text={error} />)}
        <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && deals.length === 0}
            emptyMessage={panel.empty}>
            <DealsTable workspaceId={workspaceId} deals={deals} renderActions={deal => <>
                <WatchToggle workspaceId={workspaceId.toString()} marketKey={marketKey} itemId={deal.itemId} itemName={deal.itemName} isWatched={watched.has(deal.itemId)} />
                <Button size='small' variant='ghost' disabled={busy} onClick={() => excludeItem(deal.itemId)} aria-label={format.fill(panel.excludeItem, { item: deal.itemName })}>
                    {panel.exclude}
                </Button>
            </>} />
        </QueryState>
        <DealWatchPanel key={`${workspaceId}:${marketKey}`} workspaceId={workspaceId} marketKey={marketKey} />
        <VendorCapturePanel folded key={marketKey} workspaceId={workspaceId} marketKey={marketKey} />
        <QueryState {...settings} hasData={settings.hasData}>
            {settings.isSuccess && <DealSettings workspaceId={workspaceId} preferences={preferences} />}
        </QueryState>
    </div>;
});
