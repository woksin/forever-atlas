// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';
import { Box, Typography } from '@mui/material';
import type { Guid } from '@cratis/fundamentals';
import { useBuildMarkers } from '../../../Accounts/Import/BuildMarkers/useBuildMarkers';
import { ChartHistoryForItem } from './ChartHistory';
import { DepthView } from './DepthView';
import { PriceHistoryChart } from './PriceHistoryChart';
import { ProviderCoverageTable } from './ProviderCoverageTable';
import { usePricesLabels } from '../usePricesLabels';
import { QueryState } from '../../../Design/QueryState';

export interface ItemHistoryProps {
    marketKey: string;
    itemId: number;
    workspaceId?: Guid;
    /** Latest known observation time of the item. The history is read again when it changes. */
    latestObservedAt?: Date;
}

/** Price history, ask depth and provider coverage of one item in one market scope. */
export const ItemHistory = ({ marketKey, itemId, workspaceId, latestObservedAt }: ItemHistoryProps) => {
    const { text } = usePricesLabels();
    const [result, perform] = ChartHistoryForItem.use({ marketKey, itemId });
    const history = result.data;
    const markers = useBuildMarkers(history && !history.isFixture ? workspaceId : undefined);
    const stamp = latestObservedAt ? new Date(latestObservedAt).getTime() : undefined;
    const loadedStamp = useRef(stamp);

    useEffect(() => {
        if (stamp !== loadedStamp.current) {
            loadedStamp.current = stamp;
            void perform({ marketKey, itemId });
        }
    }, [stamp, marketKey, itemId, perform]);

    const hasHistory = !!history && Array.isArray(history.points);

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!hasHistory} emptyMessage={text.history.empty}>
            {hasHistory && (
                <Box sx={{ display: 'flex', flexDirection: 'column', gap: 3 }}>
                    <Box component='section' aria-labelledby='history-title'>
                        <Typography id='history-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.history.priceHistory}</Typography>
                        <PriceHistoryChart points={history.points} buckets={history.buckets} isFixture={history.isFixture} markers={markers}
                            annotationScope={workspaceId ? { workspaceId, marketKey, itemId } : undefined} />
                    </Box>
                    <Box component='section' aria-labelledby='depth-title'>
                        <Typography id='depth-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.history.depth}</Typography>
                        <DepthView depth={history.depth} observedAt={history.depthObservedAt} />
                    </Box>
                    <Box component='section' aria-labelledby='coverage-title'>
                        <Typography id='coverage-title' variant='h6' component='h2' sx={{ mb: 1 }}>{text.history.coverage}</Typography>
                        <ProviderCoverageTable coverage={history.coverage ?? []} />
                    </Box>
                </Box>
            )}
        </QueryState>
    );
};
