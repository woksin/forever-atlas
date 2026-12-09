// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { useBuildMarkers } from '../../../Accounts/Import/BuildMarkers/useBuildMarkers';
import { ChartHistoryForItem } from './ChartHistory';
import { DepthView } from './DepthView';
import { PriceHistoryChart } from './PriceHistoryChart';
import { ProviderCoverageTable } from './ProviderCoverageTable';
import { usePricesLabels } from '../usePricesLabels';
import { QueryState } from '../../../Design/QueryState';
import '../PricesViews.css';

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
    const history = result.isReady && result.hasData ? result.data : undefined;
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
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!hasHistory} emptyMessage={text.history.empty}>
            {hasHistory && (
                <div className='prices-section prices-section--spaced'>
                    <section className='prices-section' aria-labelledby='history-title'>
                        <h2 className='prices-heading' id='history-title'>{text.history.priceHistory}</h2>
                        <PriceHistoryChart points={history.points} buckets={history.buckets} isFixture={history.isFixture} markers={markers}
                            annotationScope={workspaceId ? { workspaceId, marketKey, itemId } : undefined} />
                    </section>
                    <section className='prices-section' aria-labelledby='depth-title'>
                        <h2 className='prices-heading' id='depth-title'>{text.history.depth}</h2>
                        <DepthView depth={history.depth} observedAt={history.depthObservedAt} />
                    </section>
                    <section className='prices-section' aria-labelledby='coverage-title'>
                        <h2 className='prices-heading' id='coverage-title'>{text.history.coverage}</h2>
                        <ProviderCoverageTable coverage={history.coverage ?? []} />
                    </section>
                </div>
            )}
        </QueryState>
    );
};
