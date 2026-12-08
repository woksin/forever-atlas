// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { Guid } from '@cratis/fundamentals';
import { Message } from '@cratis/components/Display';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { formatCopper, formatRelative } from '../../../Design/format';
import { FixtureChip } from '../../MarketChips';
import { usePricesLabels } from '../usePricesLabels';
import { PriceSourceQuote, SourcesForItem } from './SourceComparison';
import '../PricesViews.css';

const disagreementPercent = 20;

const spreadOf = (quotes: PriceSourceQuote[]) => {
    const minima = quotes.filter(quote => quote.isMarketMinimum && (quote.unitCopper ?? 0) > 0).map(quote => quote.unitCopper!);
    if (minima.length < 2) return undefined;
    const min = Math.min(...minima);
    return 100 * (Math.max(...minima) - min) / min;
};


export const SourceComparisonPanel = ({ marketKey, itemId, workspaceId }: { marketKey: string; itemId: number; workspaceId?: Guid }) => {
    const { text, format, dateTime: formatDateTime } = usePricesLabels();
    const unitPrice = (copper?: number) => {
        if (copper == null) return text.comparison.unknown;
        const whole = Math.round(copper);
        return `${whole === copper ? '' : '≈ '}${formatCopper(whole, format.locale)}`;
    };
    const relativeAge = (seconds: number | undefined) => {
        if (seconds == null) return text.comparison.unknown;
        const now = new Date();
        return formatRelative(new Date(now.getTime() - seconds * 1000), now, format.locale);
    };
    const [result] = SourcesForItem.use({ marketKey, itemId, workspaceId });
    const quotes = result.data;
    const spread = spreadOf(quotes);
    return <section className='prices-section' aria-labelledby='source-comparison-title'>
        <h2 className='prices-heading' id='source-comparison-title'>{text.comparison.title}</h2>
        <p className='prices-text prices-muted'>{text.comparison.explanation}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={result.hasData && quotes.length === 0} emptyMessage={text.comparison.empty}>
            {spread !== undefined && spread > disagreementPercent && <div role='alert'><Message severity='warn' live={false}
                text={format.fill(text.comparison.disagreement, { percent: format.number(spread, 1) })} /></div>}
            {quotes.length > 0 && <NativeCardTable layout='scroll' regionClassName='prices-table-region' aria-label={text.comparison.tableLabel}>
                <thead><tr>{[text.comparison.headings.source, text.comparison.headings.basis, text.comparison.headings.price, text.comparison.headings.observed,
                    text.comparison.headings.age, text.comparison.headings.confidence, text.comparison.headings.provenance]
                    .map(heading => <th scope='col' key={heading}>{heading}</th>)}</tr></thead>
                <tbody>{quotes.map(quote => <tr key={`${quote.source}:${quote.isFixture}:${quote.basis}`}>
                    <th scope='row'>{quote.source} {quote.isFixture && <FixtureChip />}</th>
                    <td>{quote.basis}</td>
                    <td>{!quote.historyDepth?.isWarmingUp && unitPrice(quote.unitCopper)}<PriceHistoryLabel depth={quote.historyDepth} /></td>
                    <td>{formatDateTime(quote.observedAt)}</td>
                    <td>{relativeAge(quote.ageSeconds)}</td>
                    <td>{quote.confidence}</td>
                    <td>{[quote.factType, quote.providerMarketKey, quote.schemaVersion].filter(Boolean).join(' · ')}
                        {quote.retrievedAt && <span className='prices-caption'>{format.fill(text.comparison.retrieved, { time: formatDateTime(quote.retrievedAt) })}</span>}
                    </td>
                </tr>)}</tbody>
            </NativeCardTable>}
        </QueryState>
    </section>;
};
