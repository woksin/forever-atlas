// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CostBasisForItem, type ItemCostBasis } from './CostBasis';
import { costBasisText } from './costBasisText';

const detailSize = 'text-[length:var(--cratis-font-size-sm)]';
const detailText = `${detailSize} leading-[1.43]`;
const secondaryText = 'text-[color:var(--cratis-text-color-secondary)]';

const CostBasisValues = ({ basis }: { basis: ItemCostBasis }) => {
    const text = useTranslation(costBasisText);
    const { fill, instant, locale } = useMessageFormat();
    const money = (value?: number | null) => value == null ? text.unknown
        : `${value < 0 ? '−' : ''}${formatCopper(Math.abs(value), locale)}`;
    const ask = basis.ask;
    const margin = basis.lowMarginUnitCopper;
    const high = basis.highMarginUnitCopper;
    const marginValue = margin == null ? null : high == null ? fill(text.lowOnly, { low: money(margin) })
        : margin === high ? money(margin) : fill(text.range, { low: money(margin), high: money(high) });
    const askValue = !ask ? text.noAsk : fill(text.ask, {
        price: ask.medianUnitCopper == null ? fill(text.minimum, { price: money(ask.minimumUnitCopper) })
            : fill(text.spread, { minimum: money(ask.minimumUnitCopper), median: money(ask.medianUnitCopper) }),
        market: basis.marketKey,
        source: ask.source,
        fact: ask.factType,
        time: instant(ask.observedAt),
    });

    return <>
        <p className={detailText}>{fill(text.basis, { cost: money(basis.averageUnitCopper) })}</p>
        {basis.sources.length === 0 && <p className={`${detailText} ${secondaryText}`}>{text.noSources}</p>}
        {basis.sources.map(source => <p key={source.source} className={`${detailText} ${secondaryText}`}>
            {fill(text.source, {
                name: text.sources[source.source as keyof typeof text.sources] ?? source.source,
                cost: money(source.averageUnitCopper), records: source.records,
            })}
            {source.unpricedRecords > 0 && ` · ${fill(text.unpriced, { records: source.unpricedRecords })}`}
        </p>)}
        <p className={detailText}>
            {askValue}{ask?.isFixture && ` · ${text.fixture}`}{ask && !ask.isFresh && ` · ${text.notFresh}`}
        </p>
        <p className={detailText}>{marginValue == null ? text.unknownMargin : fill(text.margin, { value: marginValue })}</p>
        <small className={`${secondaryText} text-[length:var(--cratis-font-size-xs)] leading-[1.66]`}>{text.caveat}</small>
    </>;
};

interface CostBasisRequest {
    workspaceId: Guid;
    itemId: number;
    marketKey: string;
    marketLoading?: boolean;
}

export const ItemCostBasisPanel = ({ workspaceId, itemId, marketKey, marketLoading = false }: CostBasisRequest) => {
    const text = useTranslation(costBasisText);
    const [result] = CostBasisForItem.when(!marketLoading).use({ workspaceId, itemId, marketKey });
    const basis = result.data;
    const matches = basis?.workspaceId?.toString() === workspaceId.toString() && basis.itemId === itemId && basis.marketKey === marketKey;
    return <div className='flex flex-col gap-[2px]'>
        <h4 className={`${detailSize} font-[number:var(--cratis-type-weight-medium)] leading-[1.57]`}>{text.title}</h4>
        <QueryState {...result} hasData={matches} isPerforming={marketLoading || result.isPerforming} isEmpty={!matches}>
            {matches && <CostBasisValues basis={basis} />}
        </QueryState>
    </div>;
};
