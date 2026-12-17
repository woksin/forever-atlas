// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { formatCopper, formatRelative } from '../../../Design/format';
import { DemoChip, Panel, percent } from '../../../Design/Planning';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedMarket } from '../../../Market/useSelectedMarket';
import { LiquidationForWorkspace, type LiquidationEstimate } from './Liquidation';
import { liquidationText } from './liquidationText';

const LiquidationDetails = ({ estimate, market }: { estimate: LiquidationEstimate; market?: string }) => {
    const text = useTranslation(liquidationText);
    const format = useMessageFormat();
    const range = (low: number, high: number) => format.fill(text.range, {
        low: formatCopper(low, format.locale), high: formatCopper(high, format.locale),
    });
    const value = estimate.lowCopper == null || estimate.highCopper == null
        ? text.noRange : range(estimate.lowCopper, estimate.highCopper);
    return <div className='atlas-text-body'>
        <p><strong>{value}</strong>{estimate.isDemo && <> <DemoChip /></>}</p>
        <p>{format.fill(text.coverage, { priced: estimate.pricedItems, vendorOnly: estimate.vendorOnlyItems, unpriced: estimate.unpricedItems })}</p>
        <p>{estimate.oldestPriceAt ? format.fill(text.oldestPrice, { age: formatRelative(estimate.oldestPriceAt, undefined, format.locale) }) : text.noDate}</p>
        {market && <p>{format.fill(text.market, { market })}</p>}
        {estimate.contributors.length > 0 && <details>
            <summary>{text.contributors}</summary>
            <ol>
                {estimate.contributors.map(row => <li key={row.itemId}>{format.fill(text.contributor, {
                    item: row.itemName ?? format.fill(text.item, { id: row.itemId }),
                    quantity: row.quantity.toLocaleString(format.locale),
                    range: range(row.lowCopper, row.highCopper),
                })}</li>)}
            </ol>
        </details>}
        <p className='atlas-text-secondary'>{format.fill(text.method, { cut: percent(estimate.cutBasisPoints / 10_000, format.locale) })}</p>
        <p className='atlas-text-secondary'>{format.fill(text.scope, { excluded: estimate.excludedItems })}</p>
        <p>{text.separate}</p>
    </div>;
};

interface LiquidationRequest {
    workspaceId: Guid;
    characterId?: Guid;
    revision?: string;
}

const LiquidationQuery = ({ workspaceId, characterId, revision = '', market, isLoading }: LiquidationRequest & {
    market?: { key: string; label: string };
    isLoading: boolean;
}) => {
    const text = useTranslation(liquidationText);
    const args = { workspaceId, characterId, marketKey: market?.key };
    const [result, refresh] = LiquidationForWorkspace.when(!isLoading).use(args);
    useRefreshOn(revision, () => { if (!isLoading) refresh(args); });
    const estimate = !isLoading && result.isReady && result.hasData ? result.data : undefined;
    return <QueryState {...result} hasData={!!estimate} isPerforming={result.isPerforming || isLoading} isEmpty={!estimate} emptyMessage={text.noRange}>
        {estimate && <LiquidationDetails estimate={estimate} market={market?.label} />}
    </QueryState>;
};

export const LiquidationPanel = (request: LiquidationRequest) => {
    const text = useTranslation(liquidationText);
    const { selected: market, isLoading } = useSelectedMarket();
    return <Panel title={text.title}>
        <LiquidationQuery key={`${request.workspaceId}:${request.characterId ?? ''}:${market?.key ?? ''}`} {...request} market={market} isLoading={isLoading} />
    </Panel>;
};
