// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Chip, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { InflationIndex } from './Series/Series';
import { PriceBasket } from './Listing/Listing';
import { asksNotSalesLabel, percentOf, policyLabels } from './basketLabels';
import { ForecastSeries } from '../../Baselines/Viewing/Viewing';
import { formatCopper } from '../../../Design/format';
import { formatInstant } from '../../../Content/labels';
import { QueryState } from '../../../Design/QueryState';

interface InflationIndexPanelProps {
    basket: PriceBasket;
    series: ForecastSeries[];
}

const width = 640;
const height = 200;
const pad = 36;

/** Plot published points only; suppressed days are left as gaps, never drawn as zero. */
const IndexChart = ({ points }: { points: { at: number; value: number | null }[] }) => {
    const published = points.filter((p): p is { at: number; value: number } => p.value !== null);
    if (published.length === 0) return null;
    const values = [100, ...published.map(p => p.value)];
    const lo = Math.min(...values);
    const hi = Math.max(...values);
    const x0 = points[0].at;
    const x = (t: number) => pad + ((t - x0) / ((points[points.length - 1].at - x0) || 1)) * (width - pad * 2);
    const y = (v: number) => height - pad - ((v - lo) / ((hi - lo) || 1)) * (height - pad * 2);
    return (
        <svg viewBox={`0 0 ${width} ${height}`} role='img' aria-label='Inflation index by day; base period is 100' style={{ width: '100%', maxWidth: width }}>
            <line x1={pad} x2={width - pad} y1={y(100)} y2={y(100)} stroke='currentColor' strokeDasharray='3 3' opacity={0.5} />
            <text x={4} y={y(100) + 4} fontSize={11} fill='currentColor'>100</text>
            {published.map(p => <circle key={p.at} cx={x(p.at)} cy={y(p.value)} r={2.5} fill='#1976d2' />)}
        </svg>
    );
};

/** The index of one basket in one market, with the basket's definition and the coverage of every point. */
export const InflationIndexPanel = ({ basket, series }: InflationIndexPanelProps) => {
    const markets = [...new Map(series.map(s => [s.market as unknown as string, s.marketName])).entries()];
    const [market, setMarket] = useState('');
    const [version, setVersion] = useState<number>();
    const wanted = version ?? basket.latestVersion;
    const [result] = InflationIndex.when(market !== '').use(market ? { basketId: basket.id, market: market as never, version: wanted } : undefined);
    const data = result.data;
    const view = data && data.basketId?.toString() === basket.id.toString() && data.market as unknown as string === market && data.version === wanted ? data : undefined;
    const names = new Map(series.map(s => [s.item as unknown as string, s.itemName]));

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                <TextField select size='small' label='Market' value={market} onChange={e => setMarket(e.target.value)} sx={{ minWidth: 240 }}>
                    {markets.map(([key, label]) => <MenuItem key={key} value={key}>{label}</MenuItem>)}
                </TextField>
                <TextField select size='small' label='Basket version' value={wanted} onChange={e => setVersion(Number(e.target.value))} sx={{ minWidth: 160 }}>
                    {[...basket.versions].sort((a, b) => b.version - a.version).map(v => <MenuItem key={v.version} value={v.version}>Version {v.version}{v.version === basket.latestVersion ? ' (latest)' : ''}</MenuItem>)}
                </TextField>
            </Box>
            {market === '' && <Typography color='text.secondary'>Choose a market to see its index.</Typography>}
            {market !== '' && (
                <QueryState isPerforming={result.isPerforming} hasData={!!view} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!view} emptyMessage='This basket version or market is unknown.'>
                    {view && (
                        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                <Chip size='small' label='Asking prices, not sales' variant='outlined' />
                                {view.isFixture && <Chip size='small' color='warning' variant='outlined' label='Fixture data' />}
                                <Typography variant='body2'>{view.name} · version {view.version} · computed {formatInstant(view.computedAt)}</Typography>
                            </Box>
                            <Alert severity={view.isFixture ? 'warning' : 'info'}>{asksNotSalesLabel} Source: {view.sourceLabel}.</Alert>
                            <Paper variant='outlined' sx={{ p: 2 }}>
                                <Typography variant='subtitle2' component='h3'>Basket as published</Typography>
                                <Typography variant='body2'>Base period {formatInstant(view.basePeriodStart)} to {formatInstant(view.basePeriodEnd)} = {view.baseValue}. Policy: {policyLabels[view.policy]}. Daily median ask per item against its base-period median ask; the index is the weighted mean of those ratios.</Typography>
                                <TableContainer>
                                    <Table size='small' aria-label='Basket items and weights'>
                                        <TableHead><TableRow>{['Item', 'Weight', 'Base ask', 'Base observations'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow></TableHead>
                                        <TableBody>
                                            {[...view.items].map(item => {
                                                const basis = [...view.itemBases].find(b => (b.item as unknown as string) === (item.item as unknown as string));
                                                return (
                                                    <TableRow key={item.item as unknown as string}>
                                                        <TableCell>{names.get(item.item as unknown as string) ?? (item.item as unknown as string)}</TableCell>
                                                        <TableCell>{item.weight}</TableCell>
                                                        <TableCell>{basis?.basePriceCopper != null ? formatCopper(basis.basePriceCopper) : basis?.historyFound === false ? 'No history in this market' : 'No price in the base period'}</TableCell>
                                                        <TableCell>{basis?.baseObservations ?? 0}</TableCell>
                                                    </TableRow>
                                                );
                                            })}
                                        </TableBody>
                                    </Table>
                                </TableContainer>
                            </Paper>
                            {view.version !== view.latestVersion && <Alert severity='info'>A newer version ({view.latestVersion}) exists. This is version {view.version} as it was published.</Alert>}
                            <IndexChart points={[...view.points].map(p => ({ at: new Date(p.day).getTime(), value: p.value ?? null }))} />
                            {[...view.points].length === 0 && <Alert severity='info'>No day after the base period has been observed yet.</Alert>}
                            {[...view.points].length > 0 && (
                                <TableContainer>
                                    <Table size='small' aria-label='Index by day'>
                                        <TableHead><TableRow>{['Day (UTC)', 'Index', 'Coverage', 'Items', 'Missing'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow></TableHead>
                                        <TableBody>
                                            {[...view.points].map(point => (
                                                <TableRow key={new Date(point.day).getTime()}>
                                                    <TableCell>{formatInstant(point.day).slice(0, 10)}</TableCell>
                                                    <TableCell>{point.value != null ? point.value.toFixed(1) : 'Suppressed'}</TableCell>
                                                    <TableCell>{percentOf(point.coverage)} of weight</TableCell>
                                                    <TableCell>{point.itemsIncluded} of {point.itemsTotal}</TableCell>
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
