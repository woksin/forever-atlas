// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import { useMarketFormat } from '../../useMarketFormat';
import { MarketReferencesForItem } from './CrossMarket';
import { crossMarketText } from './crossMarketText';
import '../PricesViews.css';

export const CrossMarketPanel = ({ workspaceId, itemId }: { workspaceId: Guid; itemId: number }) => {
    const [result] = MarketReferencesForItem.use({ workspaceId, itemId });
    const text = useTranslation(crossMarketText);
    const { dateTime, format, price } = useMarketFormat();
    if (result.isSuccess && !result.isPerforming && result.data.length < 2) return null;
    const hints = result.data.flatMap(row => row.hints.map(hint => ({ from: row.marketKey, ...hint })));
    return <section className='prices-section' aria-labelledby='cross-market-title'>
        <h2 className='prices-heading' id='cross-market-title'>{text.title}</h2>
        <QueryState {...result} hasData={result.hasData}>
            <p className='prices-text prices-muted'>{text.basis}</p>
            <NativeCardTable layout='scroll' regionClassName='prices-table-region' aria-label={text.title}>
                <thead><tr>{[text.market, text.reference, text.freshness, text.source]
                    .map(heading => <th scope='col' key={heading}>{heading}</th>)}</tr></thead>
                <tbody>{result.data.map(row => <tr key={row.marketKey}>
                    <th scope='row'>{row.marketKey}</th>
                    <td>{price(row.referenceCopper)} <PriceHistoryLabel depth={row.historyDepth} /></td>
                    <td>
                        <FreshnessChip observedAt={row.observedAt} factType={row.factType} />
                        <span className='prices-caption'>{dateTime(row.observedAt)}</span>
                    </td>
                    <td>{row.providerId} {row.isFixture && <FixtureChip />}
                        <span className='prices-caption'>
                            {[row.canRedistribute ? text.exportAllowed : text.noExport, row.canDiscloseToAi ? text.aiAllowed : text.noAi].join(' · ')}
                        </span>
                        {!row.canRedistribute && !row.canDiscloseToAi && <span className='prices-muted-caption'>{text.local}</span>}
                    </td>
                </tr>)}</tbody>
            </NativeCardTable>
            {hints.length > 0 && <div className='prices-stack'>
                <h3 className='prices-subheading'>{text.hintTitle}</h3>
                {hints.map(hint => <p className='prices-text' key={`${hint.from}:${hint.destination}`}>
                    {format.fill(text.hint, { from: hint.from, to: hint.destination, spread: price(hint.spreadAfterCutCopper),
                        cut: format.number(hint.cutBasisPoints / 100, 2), source: hint.feeSource })}{' '}
                    {hint.depositCopper == null ? text.depositUnknown : format.fill(text.deposit, { amount: price(hint.depositCopper) })}
                </p>)}
                <p className='prices-text prices-muted'>{text.caution}</p>
            </div>}
        </QueryState>
    </section>;
};
