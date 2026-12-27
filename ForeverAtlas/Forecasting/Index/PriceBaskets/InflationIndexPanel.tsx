// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { InflationIndex } from './Series/Series';
import { BasketSimulation } from './BasketSimulation';
import { PriceBasket } from './Listing/Listing';
import { LabeledDropdown } from '../../../Design/LabeledDropdown';
import { forecastingText } from '../../forecastingText';
import { scenarioText } from '../../scenarioText';
import { useForecastLabels } from '../../useForecastLabels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ForecastSeries } from '../../Baselines/Viewing/Viewing';
import { formatCopper } from '../../../Design/format';
import { formatInstant } from '../../../Content/labels';
import { QueryState } from '../../../Design/QueryState';
import { formatRange } from '../../../Design/evidence';
import { ChartAlternative } from '../../../Design/ChartAlternative';
import { chartText } from '../../../Design/chartText';
import { summarizeSeries } from '../../../Design/chartSummary';
import '../../forecastTable.css';
import './InflationIndexPanel.css';
import '../../../Agenda/agenda.css';

interface InflationIndexPanelProps {
    basket: PriceBasket;
    series: ForecastSeries[];
}

const width = 640;
const height = 200;
const pad = 36;

/** Plot published points only; suppressed days are left as gaps, never drawn as zero. */
const IndexChart = ({ points }: { points: { at: number; value: number | null }[] }) => {
    const { index: text } = useTranslation(forecastingText);
    const alternative = useTranslation(chartText);
    const { locale, number } = useMessageFormat();
    const published = points.filter((p): p is { at: number; value: number } => p.value !== null);
    if (published.length === 0) return null;
    const values = [100, ...published.map(p => p.value)];
    const lo = Math.min(...values);
    const hi = Math.max(...values);
    const x0 = points[0].at;
    const x = (t: number) => pad + ((t - x0) / ((points[points.length - 1].at - x0) || 1)) * (width - pad * 2);
    const y = (v: number) => height - pad - ((v - lo) / ((hi - lo) || 1)) * (height - pad * 2);
    const when = (at: number) => formatInstant(new Date(at)).slice(0, 10);
    const summary = summarizeSeries({ samples: points, text: alternative, formatValue: value => number(value, 1), formatTime: when, locale });
    return (
        <ChartAlternative label={text.chartAria} summary={summary} note={published.length < points.length ? alternative.gapsNote : undefined}
            columns={[alternative.time, text.chartAria]} rows={points.map(p => [when(p.at), p.value === null ? alternative.notPublished : number(p.value, 1)])}>
        <svg viewBox={`0 0 ${width} ${height}`} role='img' aria-label={text.chartAria} style={{ width: '100%', maxWidth: width }}>
            <line x1={pad} x2={width - pad} y1={y(100)} y2={y(100)} stroke='currentColor' strokeDasharray='3 3' opacity={0.5} />
            <text x={4} y={y(100) + 4} fontSize={11} fill='currentColor'>100</text>
            {published.map(p => <circle key={p.at} cx={x(p.at)} cy={y(p.value)} r={2.5} fill='#1976d2' />)}
        </svg>
        </ChartAlternative>
    );
};

/** The index of one basket in one market, with the basket's definition and the coverage of every point. */
export const InflationIndexPanel = ({ basket, series }: InflationIndexPanelProps) => {
    const { index: text, common } = useTranslation(forecastingText);
    const format = useMessageFormat();
    const { policyLabels, percentOf } = useForecastLabels();
    const { builtIn } = useTranslation(scenarioText);
    const instant = (value: Date | string | null | undefined) => value == null ? common.unknown : formatInstant(value);
    const markets = [...new Map(series.map(s => [s.market as unknown as string, s.marketName])).entries()];
    const [market, setMarket] = useState('');
    const [version, setVersion] = useState(basket.preferredVersion ?? basket.latestVersion);
    const wanted = version;
    const [result] = InflationIndex.when(market !== '').use(market ? { basketId: basket.id, market: market as never, version: wanted } : undefined);
    const data = result.data;
    const view = data && data.basketId?.toString() === basket.id.toString() && data.market as unknown as string === market && data.version === wanted ? data : undefined;
    const names = new Map(series.map(s => [s.item as unknown as string, s.itemName]));

    return (
        <div className='inflation-index-panel'>
            <div className='inflation-index-panel__selectors'>
                <LabeledDropdown label={text.market} value={market} onChange={setMarket} className='inflation-index-panel__market' width='240px'
                    options={markets.map(([key, label]) => ({ value: key, label }))} />
                <LabeledDropdown label={text.version} value={String(wanted)} onChange={next => setVersion(Number(next))} className='inflation-index-panel__version' width='160px'
                    options={[...basket.versions].sort((a, b) => b.version - a.version).map(v => ({ value: String(v.version), label: format.fill(v.version === basket.latestVersion ? text.versionLatest : text.versionOption, { version: v.version }) }))} />
            </div>
            {market === '' && <p className='inflation-index-panel__hint'>{text.chooseMarket}</p>}
            {market !== '' && (
                <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={!!view} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!view} emptyMessage={text.unknown}>
                    {view && (
                        <div className='inflation-index-panel'>
                            <div className='inflation-index-panel__header'>
                                <Tag value={text.asksChip} />
                                {view.isFixture && <Tag severity='warn' value={common.fixtureData} />}
                                <p className='inflation-index-panel__text'>{format.fill(text.heading, { name: basket.isBuiltIn ? builtIn : view.name, version: view.version, at: instant(view.computedAt) })}</p>
                            </div>
                            <div role='alert'><Message severity={view.isFixture ? 'warn' : 'info'} live={false}>{text.asksNotSales} {format.fill(text.sourceNote, { source: view.sourceLabel })}</Message></div>
                            <Surface as='section' className='inflation-index-panel__published agenda-panel'>
                                <h3 className='inflation-index-panel__subtitle'>{text.published}</h3>
                                <p className='inflation-index-panel__text'>{format.fill(text.publishedBody, { range: formatRange(instant(view.basePeriodStart), instant(view.basePeriodEnd), format.locale), base: view.baseValue, policy: policyLabels[view.policy] })}</p>
                                <div className='forecast-scroll'>
                                    <table className='forecast-table' aria-label={text.itemsAria}>
                                        <thead><tr>{text.itemHeadings.map(h => <th scope='col' key={h}>{h}</th>)}</tr></thead>
                                        <tbody>
                                            {[...view.items].map(item => {
                                                const basis = [...view.itemBases].find(b => (b.item as unknown as string) === (item.item as unknown as string));
                                                return (
                                                    <tr key={item.item as unknown as string}>
                                                        <td>{names.get(item.item as unknown as string) ?? (item.item as unknown as string)}</td>
                                                        <td>{format.number(item.weight)}</td>
                                                        <td>{basis?.basePriceCopper != null ? formatCopper(basis.basePriceCopper, format.locale) : basis?.historyFound === false ? text.noMarketHistory : text.noBasePrice}</td>
                                                        <td>{basis?.baseObservations ?? 0}</td>
                                                    </tr>
                                                );
                                            })}
                                        </tbody>
                                    </table>
                                </div>
                            </Surface>
                            {view.version !== view.latestVersion && <div role='alert'><Message severity='info' text={format.fill(text.newerVersion, { latest: view.latestVersion, version: view.version })} live={false} /></div>}
                            <BasketSimulation key={`${view.basketId}:${view.market}:${view.version}`} points={view.points} computedAt={view.computedAt} />
                            <IndexChart points={[...view.points].map(p => ({ at: new Date(p.day).getTime(), value: p.value ?? null }))} />
                            {[...view.points].length === 0 && <div role='alert'><Message severity='info' text={text.noDays} live={false} /></div>}
                            {[...view.points].length > 0 && (
                                <div className='forecast-scroll'>
                                    <table className='forecast-table' aria-label={text.dayAria}>
                                        <thead><tr>{text.dayHeadings.map(h => <th scope='col' key={h}>{h}</th>)}</tr></thead>
                                        <tbody>
                                            {[...view.points].map(point => (
                                                <tr key={new Date(point.day).getTime()}>
                                                    <td>{formatInstant(point.day).slice(0, 10)}</td>
                                                    <td>{point.value != null ? format.number(point.value, 1) : text.suppressed}</td>
                                                    <td>{format.fill(text.coverage, { share: percentOf(point.coverage) })}</td>
                                                    <td>{format.fill(text.itemsOf, { included: point.itemsIncluded, total: point.itemsTotal })}</td>
                                                    <td>{[...point.missingItems].map(i => names.get(i as unknown as string) ?? (i as unknown as string)).join(', ') || '—'}</td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                </div>
                            )}
                        </div>
                    )}
                </QueryState>
            )}
        </div>
    );
};
