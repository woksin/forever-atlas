// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { AtlasLink } from '../../../Design/AtlasLink';
import { isItemIdLabel, ItemLabel, itemName, type ItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { ConfidenceChip, FixtureChip } from '../../MarketChips';
import { useMarketFormat } from '../../useMarketFormat';
import { watchlistText } from '../watchlistText';
import { AlertState } from '../AlertState';
import { DismissWatchlistAlert } from '../DismissingAlert/DismissingAlert';
import { WatchlistAlert } from './Listing';
import { AlertRowViewModel } from './AlertRowViewModel';
import { useStateIcon } from '../../../Design/StateIcon';
import '../Watchlist.css';

interface Props { row: WatchlistAlert; names?: ItemNames }

export const AlertRow = withViewModel<AlertRowViewModel, Props>(AlertRowViewModel, ({ viewModel, props: { row, names } }) => {
    const text = useTranslation(watchlistText).row;
    const { format, price, dateTime, relative } = useMarketFormat();
    const statusIcon = useStateIcon(row.state === AlertState.triggered ? 'attention' : 'neutral');
    const statusLabel: Record<AlertState, string> = {
        [AlertState.triggered]: text.status.triggered,
        [AlertState.snoozed]: text.status.snoozed,
        [AlertState.dismissed]: text.status.dismissed,
        [AlertState.noObservation]: text.status.noObservation,
        [AlertState.futureObservation]: text.status.futureObservation,
        [AlertState.oldObservation]: text.status.oldObservation,
        [AlertState.noAsk]: text.status.noAsk,
        [AlertState.withinThresholds]: text.status.withinThresholds,
    };
    const ageText = () => {
        if (!row.observedAt) return text.neverObserved;
        const observed = dateTime(row.observedAt);
        return row.state === AlertState.futureObservation
            ? format.fill(text.dated, { time: observed })
            : format.fill(text.observed, { age: relative(row.observedAt), time: observed });
    };
    const [command] = DismissWatchlistAlert.use();
    const { busy, failed } = viewModel;
    const itemNames = !row.isFixture && isItemIdLabel(row.itemId, row.itemName) ? names : undefined;
    const name = itemName(row.itemId, itemNames, row.itemName);
    const active = row.state === AlertState.triggered;
    const itemParams = new URLSearchParams({ workspace: row.workspaceId.toString(), market: row.marketKey });
    const below = row.belowCopper == null ? undefined : format.fill(text.atOrBelow, { price: price(row.belowCopper) });
    const above = row.aboveCopper == null ? undefined : format.fill(text.atOrAbove, { price: price(row.aboveCopper) });
    const thresholds = below && above ? format.fill(text.thresholdsJoin, { below, above }) : below ?? above ?? '';

    const dismiss = (snooze: boolean) => viewModel.dismiss(command, row, active, snooze);

    return (
        <li className='watchlist-card watchlist-card--column'>
            <div className='watchlist-inline'>
                <AtlasLink to={`/market/items/${row.itemId}?${itemParams}`}><ItemLabel itemId={row.itemId} names={itemNames} fallback={row.itemName} /></AtlasLink>
                {row.isFixture && <FixtureChip />}
                <Tag icon={statusIcon} severity={active ? 'info' : 'secondary'} value={statusLabel[row.state]} />
            </div>
            <span>{format.fill(text.latestAsk, { ask: price(row.askCopper), thresholds })}</span>
            <span className='watchlist-hint'>
                {format.fill(text.sourceLine, {
                    age: ageText(),
                    source: row.providerId ? format.fill(text.source, { provider: row.providerId, evidence: row.factType ?? text.evidenceUnknown }) : text.sourceUnavailable,
                })}
            </span>
            <div className='watchlist-inline'>
                {row.confidence ? <ConfidenceChip confidence={row.confidence} /> : <Tag severity='secondary' value={text.confidenceUnavailable} />}
                {row.state === AlertState.snoozed && row.snoozedUntil && (
                    <span className='watchlist-hint'>{format.fill(text.until, { time: dateTime(row.snoozedUntil) })}</span>
                )}
                {active && (
                    <>
                        <Button size='small' variant='ghost' disabled={busy} aria-label={format.fill(text.acknowledgeLabel, { item: name })} onClick={() => dismiss(false)}>
                            {text.acknowledge}
                        </Button>
                        <Button size='small' variant='ghost' disabled={busy} aria-label={format.fill(text.snoozeLabel, { item: row.itemName })} onClick={() => dismiss(true)}>
                            {text.snooze}
                        </Button>
                    </>
                )}
            </div>
            {failed && <Message severity='error' text={text.failed} />}
        </li>
    );
});
