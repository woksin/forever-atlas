// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Stack, Typography } from '@mui/material';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper } from '../../../Design/format';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { CostBasisForItem, type ItemCostBasis } from './CostBasis';
import { costBasisText } from './costBasisText';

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
        <Typography variant='body2'>{fill(text.basis, { cost: money(basis.averageUnitCopper) })}</Typography>
        {basis.sources.length === 0 && <Typography variant='body2' color='text.secondary'>{text.noSources}</Typography>}
        {basis.sources.map(source => <Typography key={source.source} variant='body2' color='text.secondary'>
            {fill(text.source, {
                name: text.sources[source.source as keyof typeof text.sources] ?? source.source,
                cost: money(source.averageUnitCopper), records: source.records,
            })}
            {source.unpricedRecords > 0 && ` · ${fill(text.unpriced, { records: source.unpricedRecords })}`}
        </Typography>)}
        <Typography variant='body2'>
            {askValue}{ask?.isFixture && ` · ${text.fixture}`}{ask && !ask.isFresh && ` · ${text.notFresh}`}
        </Typography>
        <Typography variant='body2'>{marginValue == null ? text.unknownMargin : fill(text.margin, { value: marginValue })}</Typography>
        <Typography variant='caption' color='text.secondary'>{text.caveat}</Typography>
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
    return <Stack spacing={0.25}>
        <Typography variant='subtitle2' component='h4'>{text.title}</Typography>
        <QueryState {...result} hasData={matches} isPerforming={marketLoading || result.isPerforming} isEmpty={!matches}>
            {matches && <CostBasisValues basis={basis} />}
        </QueryState>
    </Stack>;
};
