// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { InflationIndex } from './Series/Series';
import { BasketSimulation } from './BasketSimulation';
import { PriceBasket } from './Listing/Listing';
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
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                <TextField select size='small' label={text.market} value={market} onChange={e => setMarket(e.target.value)} sx={{ minWidth: { sm: 240 }, width: { xs: '100%', sm: 'auto' } }}>
                    {markets.map(([key, label]) => <MenuItem key={key} value={key}>{label}</MenuItem>)}
                </TextField>
                <TextField select size='small' label={text.version} value={wanted} onChange={e => setVersion(Number(e.target.value))} sx={{ minWidth: { sm: 160 }, width: { xs: '100%', sm: 'auto' } }}>
                    {[...basket.versions].sort((a, b) => b.version - a.version).map(v => <MenuItem key={v.version} value={v.version}>{format.fill(v.version === basket.latestVersion ? text.versionLatest : text.versionOption, { version: v.version })}</MenuItem>)}
                </TextField>
            </Box>
            {market === '' && <Typography color='text.secondary'>{text.chooseMarket}</Typography>}
            {market !== '' && (
                <QueryState isPerforming={result.isPerforming} hasData={!!view} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!view} emptyMessage={text.unknown}>
                    {view && (
                        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                <Chip size='small' label={text.asksChip} variant='outlined' />
                                {view.isFixture && <Chip size='small' color='warning' variant='outlined' label={common.fixtureData} />}
                                <Typography variant='body2'>{format.fill(text.heading, { name: basket.isBuiltIn ? builtIn : view.name, version: view.version, at: instant(view.computedAt) })}</Typography>
                            </Box>
                            <Alert severity={view.isFixture ? 'warning' : 'info'}>{text.asksNotSales} {format.fill(text.sourceNote, { source: view.sourceLabel })}</Alert>
                            <Paper variant='outlined' sx={{ p: 2 }}>
                                <Typography variant='subtitle2' component='h3'>{text.published}</Typography>
                                <Typography variant='body2'>{format.fill(text.publishedBody, { range: formatRange(instant(view.basePeriodStart), instant(view.basePeriodEnd), format.locale), base: view.baseValue, policy: policyLabels[view.policy] })}</Typography>
                                <TableContainer>
                                    <Table size='small' aria-label={text.itemsAria}>
                                        <TableHead><TableRow>{text.itemHeadings.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow></TableHead>
                                        <TableBody>
                                            {[...view.items].map(item => {
                                                const basis = [...view.itemBases].find(b => (b.item as unknown as string) === (item.item as unknown as string));
                                                return (
                                                    <TableRow key={item.item as unknown as string}>
                                                        <TableCell>{names.get(item.item as unknown as string) ?? (item.item as unknown as string)}</TableCell>
                                                        <TableCell>{format.number(item.weight)}</TableCell>
                                                        <TableCell>{basis?.basePriceCopper != null ? formatCopper(basis.basePriceCopper, format.locale) : basis?.historyFound === false ? text.noMarketHistory : text.noBasePrice}</TableCell>
                                                        <TableCell>{basis?.baseObservations ?? 0}</TableCell>
                                                    </TableRow>
                                                );
                                            })}
                                        </TableBody>
                                    </Table>
                                </TableContainer>
                            </Paper>
                            {view.version !== view.latestVersion && <Alert severity='info'>{format.fill(text.newerVersion, { latest: view.latestVersion, version: view.version })}</Alert>}
                            <BasketSimulation key={`${view.basketId}:${view.market}:${view.version}`} points={view.points} computedAt={view.computedAt} />
                            <IndexChart points={[...view.points].map(p => ({ at: new Date(p.day).getTime(), value: p.value ?? null }))} />
                            {[...view.points].length === 0 && <Alert severity='info'>{text.noDays}</Alert>}
                            {[...view.points].length > 0 && (
                                <TableContainer>
                                    <Table size='small' aria-label={text.dayAria}>
                                        <TableHead><TableRow>{text.dayHeadings.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow></TableHead>
                                        <TableBody>
                                            {[...view.points].map(point => (
                                                <TableRow key={new Date(point.day).getTime()}>
                                                    <TableCell>{formatInstant(point.day).slice(0, 10)}</TableCell>
                                                    <TableCell>{point.value != null ? format.number(point.value, 1) : text.suppressed}</TableCell>
                                                    <TableCell>{format.fill(text.coverage, { share: percentOf(point.coverage) })}</TableCell>
                                                    <TableCell>{format.fill(text.itemsOf, { included: point.itemsIncluded, total: point.itemsTotal })}</TableCell>
                                                    <TableCell>{[...point.missingItems].map(i => names.get(i as unknown as string) ?? (i as unknown as string)).join(', ') || '—'}</TableCell>
                                                </TableRow>
                                            ))}
                                        </TableBody>
                                    </Table>
                                </TableContainer>
                            )}
                        </Box>
                    )}
                </QueryState>
            )}
        </Box>
    );
};
