// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Button, Tooltip } from '@mui/material';
import { MdStar, MdStarBorder } from 'react-icons/md';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { watchlistText } from './watchlistText';
import { AddWatchlistItem } from './Adding/Adding';
import { RemoveWatchlistItem } from './Removing/Removing';

export interface WatchToggleProps {
    workspaceId: string;
    marketKey: string;
    itemId: number;
    itemName: string;
    isWatched: boolean;
}

/** Adds an item to the watchlist or removes it. The live watchlist query shows the accepted change. */
export const WatchToggle = ({ workspaceId, marketKey, itemId, itemName, isWatched }: WatchToggleProps) => {
    const text = useTranslation(watchlistText).toggle;
    const format = useMessageFormat();
    const [add] = AddWatchlistItem.use();
    const [remove] = RemoveWatchlistItem.use();
    const [busy, setBusy] = useState(false);
    const [failed, setFailed] = useState(false);

    const toggle = async () => {
        setBusy(true);
        setFailed(false);
        try {
            const command = isWatched ? remove : add;
            command.workspaceId = Guid.parse(workspaceId);
            command.marketKey = marketKey;
            command.itemId = itemId;
            const result = await command.execute();
            if (!result.isSuccess) setFailed(true);
        } catch {
            setFailed(true);
        } finally {
            setBusy(false);
        }
    };

    return (
        <Tooltip title={failed ? text.failedHint : isWatched ? text.remove : text.add}>
            <span>
                <Button size='small' color={failed ? 'error' : 'inherit'} onClick={toggle} disabled={busy} aria-pressed={isWatched}
                    aria-label={format.fill(isWatched ? text.stopWatching : text.watch, { item: itemName })} startIcon={isWatched ? <MdStar /> : <MdStarBorder />}>
                    {failed ? text.retry : isWatched ? text.watching : text.watchLabel}
                </Button>
            </span>
        </Tooltip>
    );
};
