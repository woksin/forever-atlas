// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Chip, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { ForecastSeries } from './Viewing';
import { ForecastForItem } from './ViewingClient';
import { SeriesPicker } from './SeriesPicker';
import { ForecastHorizon } from '../../ForecastHorizon';
import { ForecastUnavailableReason } from '../ForecastUnavailableReason';
import { forecastingText } from '../../forecastingText';
import { useForecastLabels } from '../../useForecastLabels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { formatCopper } from '../../../Design/format';
import { formatInstant } from '../../../Content/labels';
import { QueryState } from '../../../Design/QueryState';
import type { BuildMarker } from '../../../Accounts/Import/BuildMarkers/BuildMarkers';
import { BuildMarkerLines } from '../../../Accounts/Import/BuildMarkers/BuildMarkerLines';
import { BuildMarkerNotes } from '../../../Accounts/Import/BuildMarkers/BuildMarkerNotes';
import { useBuildMarkers } from '../../../Accounts/Import/BuildMarkers/useBuildMarkers';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { formatRange } from '../../../Design/evidence';
import { ChartAlternative } from '../../../Design/ChartAlternative';
import { chartText } from '../../../Design/chartText';
import { summarizeSeries } from '../../../Design/chartSummary';
import { scenarioText } from '../../scenarioText';
import { ScenariosForItem } from '../Scenarios/Scenarios';
import { ForecastScenarios } from '../Scenarios/ForecastScenarios';

interface Point { at: number; price: number | null }

const width = 640;
const height = 220;
const pad = 36;

/** Plot observed prices as dots so gaps are not interpolated, with the chosen model's band at the horizon end. */
const BandChart = ({ series, cutoff, horizonHours, band, describedBy, markers }: { series: Point[]; cutoff: number; horizonHours: number; describedBy?: string; band?: { q10: number; q50: number; q90: number }; markers: readonly BuildMarker[] }) => {
    const { forecast: text } = useTranslation(forecastingText);
    const { locale } = useMessageFormat();
    const alternative = useTranslation(chartText);
    const priced = series.filter((p): p is { at: number; price: number } => p.price !== null);
    if (priced.length === 0) return null;
    const end = cutoff + horizonHours * 3600_000;
    const x0 = priced[0].at;
    const values = [...priced.map(p => p.price), ...(band ? [band.q10, band.q90] : [])];
    const lo = Math.min(...values);
    const hi = Math.max(...values);
    const span = hi - lo || 1;
    const x = (t: number) => pad + ((t - x0) / (end - x0 || 1)) * (width - pad * 2);
    const y = (v: number) => height - pad - ((v - lo) / span) * (height - pad * 2);
    const last = priced[priced.length - 1];
    const money = (copper: number) => formatCopper(copper, locale);
    const when = (at: number) => formatInstant(new Date(at));
    const summary = summarizeSeries({ samples: priced.map(p => ({ at: p.at, value: p.price })), text: alternative, formatValue: money, formatTime: when, locale });
    const rows = [...priced.map(p => [when(p.at), money(p.price)]),
        ...(band ? [[when(end), `${money(band.q10)} / ${money(band.q50)} / ${money(band.q90)}`]] : [])];
    return (
        <ChartAlternative label={text.chartAria} summary={summary} columns={[alternative.time, band ? `${text.chartAria}; 10% / 50% / 90%` : text.chartAria]} rows={rows}>
        <svg viewBox={`0 0 ${width} ${height}`} role='img' aria-label={text.chartAria} aria-describedby={describedBy} style={{ width: '100%', maxWidth: width }}>
            <BuildMarkerLines markers={markers} from={x0} through={last.at} x={x} top={pad} bottom={height - pad} />
            {priced.map(point => <circle key={point.at} cx={x(point.at)} cy={y(point.price)} r={2} fill='currentColor' />)}
            {band && (
                <g>
                    <polygon fill='rgba(25,118,210,0.2)' points={`${x(cutoff)},${y(last.price)} ${x(end)},${y(band.q90)} ${x(end)},${y(band.q10)}`} />
                    <line x1={x(cutoff)} y1={y(last.price)} x2={x(end)} y2={y(band.q50)} stroke='#1976d2' strokeDasharray='4 3' />
                </g>
            )}
            <text x={pad} y={14} fontSize={11} fill='currentColor'>{formatCopper(hi, locale)}</text>
            <text x={pad} y={height - 8} fontSize={11} fill='currentColor'>{formatCopper(lo, locale)}</text>
        </svg>
        </ChartAlternative>
    );
};

/** Forecast per series and horizon, with the naive baseline next to every model. */
export const ForecastPanel = () => {
    const { forecast, common } = useTranslation(forecastingText);
    const whatIf = useTranslation(scenarioText);
    const format = useMessageFormat();
    const { confidenceLabels, confidenceReasonLabels, horizonLabels, percent, unavailableLabels, verdictLabels } = useForecastLabels();
    const instant = (value: Date | string | null | undefined) => value == null ? common.unknown : formatInstant(value);
    const money = (copper: number) => formatCopper(copper, format.locale);
    const [chosen, setChosen] = useState<ForecastSeries>();
    const [horizon, setHorizon] = useState<ForecastHorizon>(ForecastHorizon.oneDay);
    const [coldItem, setColdItem] = useState('');
    const [result] = ForecastForItem.when(!!chosen).use(chosen ? { market: chosen.market as never, item: chosen.item as never, horizon } : undefined);
    const data = result.data;
    const view = data && chosen && data.market === chosen.market && data.item === chosen.item && data.horizon === horizon ? data : undefined;
    const { selected: workspace } = useSelectedWorkspace();
    const analogMarket = chosen && !chosen.isFixture ? chosen.market : undefined;
    const id = /^[1-9]\d{0,9}$/.test(coldItem.trim()) && Number(coldItem) <= 2_147_483_647 ? coldItem.trim() : undefined;
    const scenarioItem = id ? `item:${id}` : chosen?.item;
    const scenarioArgs = workspace && analogMarket && scenarioItem ? { workspaceId: workspace.id, market: analogMarket, item: scenarioItem, horizon } : undefined;
    const [scenarioResult] = ScenariosForItem.when(!!scenarioArgs).use(scenarioArgs);
    const scenarioData = scenarioResult.data;
    const scenarios = scenarioArgs && scenarioData?.workspaceId?.toString() === workspace?.id.toString() && scenarioData?.market === analogMarket &&
        scenarioData?.item === scenarioItem && scenarioData?.horizon === horizon ? scenarioData : undefined;
    const markers = useBuildMarkers(view && !view.isFixture ? workspace?.id : undefined);
    const models = view ? [...view.models] : [];
    const shown = models.find(m => m.eventAdjusted && m.quantiles) ?? models.find(m => !m.isBaseline && m.quantiles) ?? models.find(m => m.quantiles);

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'start' }}>
                <SeriesPicker chosen={chosen} onChoose={setChosen} />
                <TextField select size='small' label={common.horizon} value={horizon} onChange={e => setHorizon(Number(e.target.value) as ForecastHorizon)} sx={{ minWidth: { sm: 140 }, width: { xs: '100%', sm: 'auto' } }}>
                    {(Object.entries(horizonLabels) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
                </TextField>
            </Box>
            {workspace && <TextField size='small' label={whatIf.analogItem} helperText={whatIf.useObservedMarket} disabled={!analogMarket}
                value={coldItem} onChange={event => setColdItem(event.target.value)} slotProps={{ htmlInput: { inputMode: 'numeric', maxLength: 10 } }} />}
            {scenarioArgs && id && (
                <QueryState isPerforming={scenarioResult.isPerforming} hasData={!!scenarios} isAuthorized={scenarioResult.isAuthorized} isSuccess={scenarioResult.isSuccess}>
                    {scenarios && <ForecastScenarios scenarios={scenarios} />}
                </QueryState>
            )}
            {chosen && (
                <QueryState isPerforming={result.isPerforming} hasData={!!view} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={!view} emptyMessage={forecast.noHistory}>
                    {view && (
                        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                            <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                {view.isFixture && <Chip size='small' color='warning' variant='outlined' label={common.fixtureData} />}
                                <Typography variant='body2' color='text.secondary'>{format.fill(forecast.source, { source: view.sourceLabel, cutoff: instant(view.cutoff), range: formatRange(instant(view.windowStart), instant(view.windowEnd), format.locale), observations: view.observations, missing: view.missingPrices })}</Typography>
                            </Box>
                            <PriceHistoryLabel depth={view.historyDepth} />
                            <Alert severity='info'>{forecast.notAPromise}</Alert>
                            <ForecastScenarios adjustment={view.eventAdjustment} scenarios={id ? undefined : scenarios} />
                            {view.unavailable !== ForecastUnavailableReason.none
                                ? <Alert severity='warning'>{unavailableLabels[view.unavailable]}</Alert>
                                : (
                                    <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap', alignItems: 'center' }}>
                                        {view.confidence != null && <Chip size='small' label={format.fill(forecast.confidence, { level: confidenceLabels[view.confidence] })} />}
                                        {view.confidenceReasons.map(r => <Chip key={r} size='small' variant='outlined' label={confidenceReasonLabels[r]} />)}
                                    </Box>
                                )}
                            <Paper variant='outlined' sx={{ p: 2 }}>
                                <BandChart
                                    series={view.series.map(o => ({ at: new Date(o.observedAt).getTime(), price: o.priceCopper ?? null }))}
                                    cutoff={new Date(view.cutoff).getTime()}
                                    horizonHours={horizon}
                                    describedBy='forecast-chart-summary'
                                    markers={markers}
                                    band={shown?.quantiles ? { q10: shown.quantiles.q10, q50: shown.quantiles.q50, q90: shown.quantiles.q90 } : undefined} />
                                <Typography id='forecast-chart-summary' variant='caption' color='text.secondary'>
                                    {view.lastPriceCopper == null ? forecast.lastPriceUnknown : format.fill(forecast.lastPrice, { price: money(view.lastPriceCopper), time: instant(view.lastPricedAt) })}{shown ? format.fill(forecast.band, { name: shown.name }) : ''}
                                </Typography>
                                {view.windowStart && view.windowEnd && <BuildMarkerNotes markers={markers}
                                    from={new Date(view.windowStart).getTime()} through={new Date(view.windowEnd).getTime()} />}
                            </Paper>
                            <TableContainer component={Paper} variant='outlined'>
                                <Table size='small' aria-label={forecast.modelsAria}>
                                    <TableHead>
                                        <TableRow>{forecast.headings.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                    </TableHead>
                                    <TableBody>
                                        {models.map(m => (
                                            <TableRow key={m.modelId} title={m.explanation}>
                                                <TableCell>{m.name}{m.isBaseline ? forecast.baseline : ''}{m.eventAdjusted ? forecast.contentAdjusted : ''}</TableCell>
                                                <TableCell>{m.quantiles ? money(m.quantiles.q10) : '—'}</TableCell>
                                                <TableCell>{m.quantiles ? money(m.quantiles.q50) : '—'}</TableCell>
                                                <TableCell>{m.quantiles ? money(m.quantiles.q90) : '—'}</TableCell>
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
                                <Typography variant='body2' color='text.secondary'>{format.fill(forecast.contentChanges, { times: view.contentMarkers.map(c => instant(c.effectiveAt)).join(', ') })}</Typography>
                            )}
                        </Box>
                    )}
                </QueryState>
            )}
        </Box>
    );
};
