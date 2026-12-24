import { ExportAudience, ExportNotice } from '../../../Exporting/ExportNotice';
import { useState } from 'react';
import { Button, ToggleGroup } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { AboutNumbers } from '../../../Design/AboutNumbers';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { isItemIdLabel, ItemLabel, type ItemNames, useItemNames } from '../../../Inventory/ItemCatalog/Listing/ItemLabel';
import { evidenceAgeMarkers } from '../../../Design/evidence';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { marketEvidenceAge } from '../../marketFormat';
import { usePortfolioLabels } from '../usePortfolioLabels';
import { CurrentManualHolding, ItemTradingPerformance, RealizedAuctionSales, TradePerformance, TradePerformanceInWorkspace } from './TradePerformance';
import { downloadTradingCsv } from './tradePerformanceCsv';
import { formatRange } from '../../../Design/evidence';
import '../Portfolio.css';

const windows = [7, 30, 90];

const SalesCells = ({ sales }: { sales?: RealizedAuctionSales }) => {
    const { text, price: formatPrice, quantity: formatQuantity } = usePortfolioLabels();
    if (!sales) return <>{Array.from({ length: 8 }, (_, index) => <td key={index} className='portfolio-table__end'>—</td>)}</>;

    return (
        <>
            <td className='portfolio-table__end'>{sales.unitsSold == null ? text.common.unknown : formatQuantity(sales.unitsSold)}</td>
            <td className='portfolio-table__end'>{formatQuantity(sales.invoices)}</td>
            <td className='portfolio-table__end'>{formatPrice(sales.grossCopper)}</td>
            <td className='portfolio-table__end'>{formatPrice(sales.feesCopper)}</td>
            <td className='portfolio-table__end'>{formatPrice(sales.returnedDepositCopper)}</td>
            <td className='portfolio-table__end'>{formatPrice(sales.netCopper)}</td>
            <td className='portfolio-table__end'>{sales.costBasisCopper == null ? text.performance.unknownCost : formatPrice(sales.costBasisCopper)}</td>
            <td className='portfolio-table__end'>{sales.marginCopper == null ? text.common.unknown : formatPrice(sales.marginCopper)}</td>
        </>
    );
};

const HoldingCells = ({ holding }: { holding?: CurrentManualHolding }) => {
    const { text, format, price: formatPrice, quantity: formatQuantity, dateTime: formatDateTime, freshnessLabels } = usePortfolioLabels();
    const referenceAt = holding?.referenceObservedAt;
    const { freshness, assessment } = marketEvidenceAge(referenceAt, undefined, useEvidenceAgeLimits());
    return (
        <>
            <td className='portfolio-table__end'>{formatQuantity(holding?.quantity)}</td>
            <td className='portfolio-table__end'>{formatPrice(holding?.costBasisCopper)}</td>
            <td className='portfolio-table__end'>
                {holding && holding.unrealizedCopper == null ? text.common.unknown : formatPrice(holding?.unrealizedCopper)}
                {referenceAt && <span className='portfolio-caption'>
                    {format.fill(text.performance.reference, {
                        prefix: holding?.isFixture ? text.performance.fixturePrefix : '', state: freshnessLabels[freshness], time: formatDateTime(referenceAt),
                    })}{evidenceAgeMarkers(assessment, format.locale).map(marker => ` · ${marker}`).join('')}
                </span>}
            </td>
        </>
    );
};

const PerformanceRow = ({ row, names }: { row: ItemTradingPerformance; names?: ItemNames }) => {
    const { text, format, quantity: formatQuantity } = usePortfolioLabels();
    return (
    <tr>
        <th scope='row'>
            {row.itemId != null && isItemIdLabel(row.itemId, row.itemName)
                ? <ItemLabel itemId={row.itemId} names={names} />
                : row.itemName}
            <span className='portfolio-caption'>
                {row.market}{row.itemId == null ? text.performance.noResolvedId : format.fill(text.performance.withId, { id: row.itemId })}
            </span>
        </th>
        <SalesCells sales={row.sales} />
        <td className='portfolio-table__end'>{formatQuantity(row.listingsPastScheduledEnd)}</td>
        <HoldingCells holding={row.holding} />
    </tr>
    );
};

const PerformanceTable = ({ data, names }: { data: TradePerformance; names?: ItemNames }) => {
    const { text, format } = usePortfolioLabels();
    const headings = text.performance.headings;
    const amountHeaders = [headings.unitsSold, headings.invoices, headings.gross, headings.fees, headings.deposit, headings.net, headings.costBasis, headings.margin,
        headings.pastEnd, headings.units, headings.currentBasis, headings.unrealized];
    return (
    <>
        <span className='portfolio-caption'>{format.fill(text.performance.range, { range: formatRange(data.fromDate, data.throughDate, format.locale) })}</span>
        <NativeCardTable layout='scroll' aria-labelledby='trade-performance-title' className='portfolio-table--wide' regionClassName='portfolio-table-region'>
            <thead>
                <tr>
                    <th scope='col'>{text.performance.itemMarket}</th>
                    {amountHeaders.map(label => <th key={label} scope='col' className='portfolio-table__end'>{label}</th>)}
                </tr>
            </thead>
            <tbody>{data.rows?.map(row => <PerformanceRow key={row.key} row={row} names={names} />)}</tbody>
        </NativeCardTable>
    </>
    );
};

export const TradePerformancePanel = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const { text: portfolioLabels, format } = usePortfolioLabels();
    const text = portfolioLabels.performance;
    const [days, setDays] = useState(30);
    const [timeZone] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC');
    const [result] = TradePerformanceInWorkspace.use({ workspaceId, days, timeZoneId: timeZone });
    const data = result.isReady && result.hasData ? result.data : undefined;
    const names = useItemNames(isDemo ? undefined : workspaceId);
    const hasRows = Boolean(data?.rows?.length);
    const canExport = result.isSuccess && result.isAuthorized && !result.isPerforming && hasRows;

    return (
        <section aria-labelledby='trade-performance-title' className='portfolio-section'>
            <h2 id='trade-performance-title' className='portfolio-title'>{text.title}</h2>
            {isDemo && <div role='alert'><Message severity='info' text={text.demo} live={false} /></div>}
            <div className='portfolio-row'>
                <ToggleGroup aria-label={text.period} value={String(days)} onChange={value => setDays(Number(value))}
                    options={windows.map(value => ({ value: String(value), label: format.fill(text.days, { count: value }) }))} />
                <ExportNotice audience={ExportAudience.Private} />
                <Button variant='outline' size='small' disabled={!canExport} onClick={() => { if (data) downloadTradingCsv(data, timeZone, isDemo); }}>{text.download}</Button>
            </div>
            <p className='portfolio-secondary'>{text.explanation}</p>
            <AboutNumbers>{format.fill(text.explanationDetails, { timeZone })}</AboutNumbers>
            <QueryState {...result} hasData={result.hasData} isEmpty={!data?.inputError && !hasRows} emptyMessage={text.empty}>
                {data?.inputError ? <div role='alert'><Message severity='warn' text={data.inputError} live={false} /></div> : data && <PerformanceTable data={data} names={names} />}
            </QueryState>
            <span className='portfolio-caption'>{text.footnote}</span>
        </section>
    );
};
