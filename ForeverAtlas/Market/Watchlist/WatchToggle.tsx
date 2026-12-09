// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Button } from '@cratis/components/Common';
import { MdStar, MdStarBorder } from 'react-icons/md';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { watchlistText } from './watchlistText';
import { AddWatchlistItem } from './Adding/Adding';
import { RemoveWatchlistItem } from './Removing/Removing';
import { WatchToggleViewModel } from './WatchToggleViewModel';

export interface WatchToggleProps {
    workspaceId: string;
    marketKey: string;
    itemId: number;
    itemName: string;
    isWatched: boolean;
}

/** Adds an item to the watchlist or removes it. The live watchlist query shows the accepted change. */
export const WatchToggle = withViewModel<WatchToggleViewModel, WatchToggleProps>(WatchToggleViewModel, ({ viewModel, props: { workspaceId, marketKey, itemId, itemName, isWatched } }) => {
    const text = useTranslation(watchlistText).toggle;
    const format = useMessageFormat();
    const [add] = AddWatchlistItem.use();
    const [remove] = RemoveWatchlistItem.use();
    const { busy, failed } = viewModel;
    const toggle = () => viewModel.toggle(add, remove, isWatched, workspaceId, marketKey, itemId);

    return (
        <Button size='small' variant='ghost' tone={failed ? 'critical' : undefined} onClick={toggle} disabled={busy} aria-pressed={isWatched}
            tooltip={failed ? text.failedHint : isWatched ? text.remove : text.add}
            aria-label={format.fill(isWatched ? text.stopWatching : text.watch, { item: itemName })} icon={isWatched ? <MdStar /> : <MdStarBorder />}>
            {failed ? text.retry : isWatched ? text.watching : text.watchLabel}
        </Button>
    );
});
