// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Chip, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { AvailableSeries, ForecastForItem } from './Viewing';
import { ForecastHorizon } from '../../ForecastHorizon';
import { ForecastUnavailableReason } from '../ForecastUnavailableReason';
import { confidenceLabels, confidenceReasonLabels, horizonLabels, percent, unavailableLabels, verdictLabels } from '../../forecastLabels';
import { formatCopper } from '../../../Design/format';
import { formatInstant } from '../../../Content/labels';
import { QueryState } from '../../../Design/QueryState';

interface Point { at: number; price: number | null }

const width = 640;
const height = 220;
const pad = 36;

/** Plain SVG: price history, plus the q10-q90 band and q50 of the chosen model at the horizon end. */
const BandChart = ({ series, cutoff, horizonHours, band }: { series: Point[]; cutoff: number; horizonHours: number; band?: { q10: number; q50: number; q90: number } }) => {
    const priced = series.filter(p => p.price !== null) as { at: number; price: number }[];
    if (priced.length === 0) return null;
    const end = cutoff + horizonHours * 3600_000;
    const x0 = priced[0].at;
    const values = [...priced.map(p => p.price), ...(band ? [band.q10, band.q90] : [])];
    const lo = Math.min(...values);
    const hi = Math.max(...values);
    const span = hi - lo || 1;
    const x = (t: number) => pad + ((t - x0) / (end - x0 || 1)) * (width - pad * 2);
    const y = (v: number) => height - pad - ((v - lo) / span) * (height - pad * 2);
    const line = priced.map((p, i) => `${i === 0 ? 'M' : 'L'}${x(p.at).toFixed(1)},${y(p.price).toFixed(1)}`).join(' ');
    const last = priced[priced.length - 1];
    return (
        <svg viewBox={`0 0 ${width} ${height}`} role='img' aria-label='Price history with forecast range' style={{ width: '100%', maxWidth: width }}>
            <path d={line} fill='none' stroke='currentColor' strokeWidth={1.5} />
            {band && (
                <g>
                    <polygon fill='rgba(25,118,210,0.2)' points={`${x(cutoff)},${y(last.price)} ${x(end)},${y(band.q90)} ${x(end)},${y(band.q10)}`} />
                    <line x1={x(cutoff)} y1={y(last.price)} x2={x(end)} y2={y(band.q50)} stroke='#1976d2' strokeDasharray='4 3' />
                </g>
            )}
            <text x={pad} y={14} fontSize={11} fill='currentColor'>{formatCopper(hi)}</text>
            <text x={pad} y={height - 8} fontSize={11} fill='currentColor'>{formatCopper(lo)}</text>
        </svg>
    );
};

/** Forecast per series and horizon, with the naive baseline next to every model. */
export const ForecastPanel = () => {
    const [seriesList] = AvailableSeries.use();
    const [pick, setPick] = useState('');
    const [horizon, setHorizon] = useState<ForecastHorizon>(ForecastHorizon.oneDay);
    const chosen = seriesList.data.find(s => `${s.market}|${s.item}` === pick) ?? seriesList.data[0];
    const [result] = ForecastForItem.when(!!chosen).use(chosen ? { market: chosen.market as never, item: chosen.item as never, horizon } : undefined);
    const view = result.data;
    const models = view ? [...view.models] : [];
    const shown = models.find(m => !m.isBaseline && m.quantiles) ?? models.find(m => m.quantiles);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <QueryState isPerforming={seriesList.isPerforming} hasData={seriesList.hasData} isAuthorized={seriesList.isAuthorized} isSuccess={seriesList.isSuccess} isEmpty={seriesList.data.length === 0} emptyMessage='No price series are available. Forecasting has no price source connected yet; the fixture source supplies synthetic series.'>
                <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                    <TextField select size='small' label='Series' value={chosen ? `${chosen.market}|${chosen.item}` : ''} onChange={e => setPick(e.target.value)} sx={{ minWidth: 280 }}>
                        {seriesList.data.map(s => <MenuItem key={`${s.market}|${s.item}`} value={`${s.market}|${s.item}`}>{s.itemName} · {s.marketName}{s.isFixture ? ' (fixture)' : ''}</MenuItem>)}
                    </TextField>
                    <TextField select size='small' label='Horizon' value={horizon} onChange={e => setHorizon(Number(e.target.value) as ForecastHorizon)} sx={{ minWidth: 140 }}>
                        {(Object.entries(horizonLabels) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
                    </TextField>
                </Box>
            </QueryState>
            {chosen && (
                <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!view} emptyMessage='The price source has no history for this series.'>
                    {view && (
                        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                {view.isFixture && <Chip size='small' color='warning' variant='outlined' label='Fixture data' />}
                                <Typography variant='body2' color='text.secondary'>Source: {view.sourceLabel} · cutoff {formatInstant(view.cutoff)} · window {formatInstant(view.windowStart)} to {formatInstant(view.windowEnd)} · {view.observations} observations, {view.missingPrices} without a price</Typography>
                            </Box>
                            <Alert severity='info'>A forecast is a range with a record, not a promise. Every model is shown next to the naive last-price baseline.</Alert>
                            {view.unavailable !== ForecastUnavailableReason.none
                                ? <Alert severity='warning'>{unavailableLabels[view.unavailable]}</Alert>
                                : (
                                    <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                                        {view.confidence != null && <Chip size='small' label={`Confidence: ${confidenceLabels[view.confidence]}`} />}
                                        {view.confidenceReasons.map(r => <Chip key={r} size='small' variant='outlined' label={confidenceReasonLabels[r]} />)}
                                    </Box>
                                )}
                            <Paper variant='outlined' sx={{ p: 2 }}>
                                <BandChart
                                    series={view.series.map(o => ({ at: new Date(o.observedAt).getTime(), price: o.priceCopper ?? null }))}
                                    cutoff={new Date(view.cutoff).getTime()}
                                    horizonHours={horizon}
                                    band={shown?.quantiles ? { q10: shown.quantiles.q10, q50: shown.quantiles.q50, q90: shown.quantiles.q90 } : undefined} />
                                <Typography variant='caption' color='text.secondary'>
                                    Last price {view.lastPriceCopper == null ? 'unknown' : `${formatCopper(view.lastPriceCopper)} at ${formatInstant(view.lastPricedAt)}`}.{shown ? ` Band: ${shown.name}.` : ''}
                                </Typography>
                            </Paper>
                            <TableContainer component={Paper} variant='outlined'>
                                <Table size='small' aria-label='Models'>
                                    <TableHead>
                                        <TableRow>{['Model', 'q10', 'q50', 'q90', 'Vs naive', 'Cutoffs', 'Error', 'Naive error', 'Coverage'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                    </TableHead>
                                    <TableBody>
                                        {models.map(m => (
                                            <TableRow key={m.modelId} title={m.explanation}>
                                                <TableCell>{m.name}{m.isBaseline ? ' (baseline)' : ''}{m.eventAdjusted ? ' · content-adjusted' : ''}</TableCell>
                                                <TableCell>{m.quantiles ? formatCopper(m.quantiles.q10) : '—'}</TableCell>
                                                <TableCell>{m.quantiles ? formatCopper(m.quantiles.q50) : '—'}</TableCell>
                                                <TableCell>{m.quantiles ? formatCopper(m.quantiles.q90) : '—'}</TableCell>
                                                <TableCell>{verdictLabels[m.verdict]}</TableCell>
                                                <TableCell>{m.evaluatedCutoffs}</TableCell>
                                                <TableCell>{percent(m.meanRelativeError)}</TableCell>
                                                <TableCell>{percent(m.naiveMeanRelativeError)}</TableCell>
                                                <TableCell>{percent(m.intervalCoverage)}</TableCell>
                                            </TableRow>
                                        ))}
                                    </TableBody>
                                </Table>
                            </TableContainer>
                            {view.contentMarkers.length > 0 && (
                                <Typography variant='body2' color='text.secondary'>Verified content changes touching this item: {view.contentMarkers.map(c => formatInstant(c.effectiveAt)).join(', ')}.</Typography>
                            )}
                        </Box>
                    )}
                </QueryState>
            )}
        </Box>
    );
};
