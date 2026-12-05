// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { Alert, Box, Button, Chip, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { RequestBacktest } from './Requesting/Requesting';
import { BacktestsInWorkspace } from './Listing/Listing';
import { BacktestStatus } from './Listing/BacktestStatus';
import { AvailableSeries } from '../Baselines/Viewing/Viewing';
import { ForecastHorizon } from '../ForecastHorizon';
import { NaiveVerdict } from '../Baselines/NaiveVerdict';
import { failureLabels, horizonLabels, percent, verdictLabels } from '../forecastLabels';
import { formatInstant, parseUtcInput } from '../../Content/labels';
import { runCommand } from '../../Content/runCommand';
import { QueryState } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';

const statusLabels: Record<BacktestStatus, string> = {
    [BacktestStatus.requested]: 'Running',
    [BacktestStatus.completed]: 'Completed',
    [BacktestStatus.failed]: 'Failed',
};

const toInput = (date: Date) => date.toISOString().slice(0, 16);

/** Request a walk-forward backtest and see every run, including failed ones. */
export const BacktestPanel = () => {
    const { selected } = useSelectedWorkspace();
    const [command] = RequestBacktest.use();
    const [seriesList] = AvailableSeries.use();
    const [pick, setPick] = useState('');
    const [horizon, setHorizon] = useState<ForecastHorizon>(ForecastHorizon.oneDay);
    const [from, setFrom] = useState(toInput(new Date(Date.now() - 14 * 86400_000)));
    const [to, setTo] = useState(toInput(new Date()));
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const [runs] = BacktestsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const chosen = seriesList.data.find(s => `${s.market}|${s.item}` === pick);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        const start = parseUtcInput(from);
        const end = parseUtcInput(to);
        if (!selected || !chosen || !start || !end) return;
        setBusy(true);
        command.workspaceId = selected.id;
        command.market = chosen.market as never;
        command.items = [chosen.item] as never;
        command.horizon = horizon;
        command.from = start;
        command.to = end;
        setError(await runCommand(command, 'The backtest could not be requested.'));
        setBusy(false);
    };

    const sorted = [...runs.data].sort((a, b) => new Date(b.requestedAt).getTime() - new Date(a.requestedAt).getTime());

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Alert severity='info'>A backtest walks forward over past prices and compares every model with the naive last-price baseline. Models that do not beat naive are kept and shown.</Alert>
            <Box component='form' onSubmit={submit} sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center' }}>
                <QueryState isPerforming={seriesList.isPerforming} hasData={seriesList.hasData} isAuthorized={seriesList.isAuthorized} isSuccess={seriesList.isSuccess} isEmpty={seriesList.data.length === 0} emptyMessage='No price series are available.'>
                    <TextField select size='small' label='Series' value={chosen ? pick : ''} onChange={e => setPick(e.target.value)} helperText='Choose stored Market history or the offline fixture.' sx={{ minWidth: 260 }}>
                        {seriesList.data.map(s => <MenuItem key={`${s.market}|${s.item}`} value={`${s.market}|${s.item}`}>{s.itemName} · {s.marketName}{s.isFixture ? ' (fixture)' : ''}</MenuItem>)}
                    </TextField>
                </QueryState>
                <TextField select size='small' label='Horizon' value={horizon} onChange={e => setHorizon(Number(e.target.value) as ForecastHorizon)} sx={{ minWidth: 130 }}>
                    {(Object.entries(horizonLabels) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
                </TextField>
                <TextField size='small' label='From (UTC)' type='datetime-local' value={from} onChange={e => setFrom(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField size='small' label='To (UTC)' type='datetime-local' value={to} onChange={e => setTo(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                <Button type='submit' variant='contained' disabled={busy || !selected || !chosen}>{busy ? 'Running…' : 'Run backtest'}</Button>
            </Box>
            {error && <Alert severity='error'>{error}</Alert>}
            <QueryState isPerforming={runs.isPerforming} hasData={runs.hasData} isAuthorized={runs.isAuthorized} isSuccess={runs.isSuccess} isEmpty={sorted.length === 0} emptyMessage='No backtests yet.'>
                {sorted.map(run => (
                    <Paper key={run.id.toString()} variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                            <Chip size='small' color={run.status === BacktestStatus.failed ? 'error' : run.status === BacktestStatus.completed ? 'success' : 'default'} label={statusLabels[run.status]} />
                            {run.isFixture && <Chip size='small' color='warning' variant='outlined' label='Fixture data' />}
                            <Typography variant='body2'>{horizonLabels[run.horizon]} horizon · {formatInstant(run.from)} to {formatInstant(run.to)} · {[...run.items].join(', ')} · requested {formatInstant(run.requestedAt)}</Typography>
                        </Box>
                        <Typography variant='body2' color='text.secondary'>Source: {run.sourceLabel ?? seriesList.data.find(s => s.market === run.market)?.marketName ?? run.market}</Typography>
                        {run.status === BacktestStatus.failed && run.failureReason != null && <Alert severity='warning'>{failureLabels[run.failureReason]}</Alert>}
                        {run.status === BacktestStatus.completed && (
                            <TableContainer>
                                <Table size='small' aria-label='Model metrics'>
                                    <TableHead>
                                        <TableRow>{['Model', 'Cutoffs', 'Series beating naive', 'Error', 'Naive error', 'Coverage', 'Verdict'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                                    </TableHead>
                                    <TableBody>
                                        {[...run.modelSummaries].map(m => {
                                            const verdict = m.isBaseline ? NaiveVerdict.baseline
                                                : m.seriesWithVerdict === 0 ? NaiveVerdict.notEvaluated
                                                    : m.seriesBeatingNaive === m.seriesWithVerdict ? NaiveVerdict.beatsNaive : NaiveVerdict.noBetterThanNaive;
                                            return (
                                                <TableRow key={m.modelId}>
                                                    <TableCell>{m.modelName}</TableCell>
                                                    <TableCell>{m.evaluated}</TableCell>
                                                    <TableCell>{m.seriesBeatingNaive} / {m.seriesWithVerdict}</TableCell>
                                                    <TableCell>{percent(m.meanRelativeError)}</TableCell>
                                                    <TableCell>{percent(m.naiveMeanRelativeError)}</TableCell>
                                                    <TableCell>{percent(m.intervalCoverage)}</TableCell>
                                                    <TableCell>{verdictLabels[verdict]}</TableCell>
                                                </TableRow>
                                            );
                                        })}
                                    </TableBody>
                                </Table>
                            </TableContainer>
                        )}
                        {run.status === BacktestStatus.completed && [...run.itemResults].map(r => (
                            <Typography key={r.item.toString()} variant='caption' color='text.secondary'>
                                {r.itemName}: {r.historyFound ? `${r.evaluated} of ${r.cutoffs} cutoffs evaluated; skipped ${r.insufficientHistory} for short history, ${r.staleData} stale, ${r.noObservations} without observations, ${r.missingRealized} without a realized price.` : 'no price history found.'}
                            </Typography>
                        ))}
                    </Paper>
                ))}
            </QueryState>
        </Box>
    );
};
