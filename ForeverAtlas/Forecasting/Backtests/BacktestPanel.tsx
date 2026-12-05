// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Chip, MenuItem, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { RequestBacktest } from './Requesting/Requesting';
import { BacktestRun, BacktestsInWorkspace } from './Listing/Listing';
import { CancelBacktest } from './Cancelling/Cancelling';
import { BacktestStatus } from './Listing/BacktestStatus';
import { ForecastSeries } from '../Baselines/Viewing/Viewing';
import { SeriesPicker } from '../Baselines/Viewing/SeriesPicker';
import { ForecastHorizon } from '../ForecastHorizon';
import { NaiveVerdict } from '../Baselines/NaiveVerdict';
import { forecastingText } from '../forecastingText';
import { useForecastLabels } from '../useForecastLabels';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { formatInstant, parseUtcInput } from '../../Content/labels';
import { runCommand } from '../../Content/runCommand';
import { QueryState } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { formatRange } from '../../Design/evidence';

const toInput = (date: Date) => date.toISOString().slice(0, 16);

/** Request a walk-forward backtest and see every run, including failed ones. */
export const BacktestPanel = () => {
    const { backtest, common } = useTranslation(forecastingText);
    const format = useMessageFormat();
    const { failureLabels, horizonLabels, percent, statusLabels, verdictLabels } = useForecastLabels();
    const instant = (value: Date | string | null | undefined) => value == null ? common.unknown : formatInstant(value);
    const { selected } = useSelectedWorkspace();
    const [command] = RequestBacktest.use();
    const [cancelCommand] = CancelBacktest.use();
    const [cancelling, setCancelling] = useState(false);
    const [cancelError, setCancelError] = useState(false);
    const [chosen, setChosen] = useState<ForecastSeries>();
    const [horizon, setHorizon] = useState<ForecastHorizon>(ForecastHorizon.oneDay);
    const [from, setFrom] = useState(toInput(new Date(Date.now() - 14 * 86400_000)));
    const [to, setTo] = useState(toInput(new Date()));
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const [runs] = BacktestsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);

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
        setError(await runCommand(command, backtest.requestFailed));
        setBusy(false);
    };

    const cancel = async (run: BacktestRun) => {
        if (!selected || cancelling) return;
        setCancelling(true);
        cancelCommand.workspaceId = selected.id;
        cancelCommand.backtestId = run.id;
        setCancelError(!!await runCommand(cancelCommand, backtest.cancelFailed));
        setCancelling(false);
    };

    const sorted = [...runs.data].sort((a, b) => new Date(b.requestedAt).getTime() - new Date(a.requestedAt).getTime());

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Alert severity='info'>{backtest.intro}</Alert>
            {cancelError && <Alert severity='error'>{backtest.cancelFailed}</Alert>}
            <Box component='form' onSubmit={submit} sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center' }}>
                <SeriesPicker chosen={chosen} onChoose={setChosen} />
                <TextField select size='small' label={common.horizon} value={horizon} onChange={e => setHorizon(Number(e.target.value) as ForecastHorizon)} sx={{ minWidth: 130 }}>
                    {(Object.entries(horizonLabels) as [string, string][]).map(([value, label]) => <MenuItem key={value} value={Number(value)}>{label}</MenuItem>)}
                </TextField>
                <TextField size='small' label={backtest.from} type='datetime-local' value={from} onChange={e => setFrom(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField size='small' label={backtest.to} type='datetime-local' value={to} onChange={e => setTo(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                <Button type='submit' variant='contained' disabled={busy || !selected || !chosen}>{busy ? backtest.running : backtest.run}</Button>
            </Box>
            {error && <Alert severity='error'>{error}</Alert>}
            <QueryState isPerforming={runs.isPerforming} hasData={runs.hasData} isAuthorized={runs.isAuthorized} isSuccess={runs.isSuccess} isEmpty={sorted.length === 0} emptyMessage={backtest.empty}>
                {sorted.map(run => (
                    <Paper key={run.id.toString()} variant='outlined' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                            <Chip size='small' color={run.status === BacktestStatus.failed ? 'error' : run.status === BacktestStatus.completed ? 'success' : 'default'} label={statusLabels[run.status]} />
                            {run.status === BacktestStatus.requested && <Button size='small' disabled={cancelling} onClick={() => void cancel(run)}>{backtest.cancel}</Button>}
                            {run.isFixture && <Chip size='small' color='warning' variant='outlined' label={common.fixtureData} />}
                            <Typography variant='body2'>{format.fill(backtest.summary, { horizon: horizonLabels[run.horizon], range: formatRange(instant(run.from), instant(run.to), format.locale), items: [...run.items].join(', '), requested: instant(run.requestedAt) })}</Typography>
                        </Box>
                        <Typography variant='body2' color='text.secondary'>{format.fill(backtest.source, { source: run.sourceLabel ?? (chosen?.market === run.market ? chosen.marketName : run.market) })}</Typography>
                        {run.status === BacktestStatus.failed && run.failureReason != null && <Alert severity='warning'>{failureLabels[run.failureReason]}</Alert>}
                        {run.status === BacktestStatus.completed && (
                            <TableContainer>
                                <Table size='small' aria-label={backtest.metricsAria}>
                                    <TableHead>
                                        <TableRow>{backtest.headings.map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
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
                                {r.historyFound
                                    ? format.fill(backtest.itemResult, { item: r.itemName, evaluated: r.evaluated, cutoffs: r.cutoffs, short: r.insufficientHistory, stale: r.staleData, none: r.noObservations, missing: r.missingRealized })
                                        + (r.aggregatedObservations ? format.fill(backtest.itemAggregated, { aggregated: r.aggregatedObservations }) : '')
                                    : format.fill(backtest.itemNoHistory, { item: r.itemName })}
                            </Typography>
                        ))}
                    </Paper>
                ))}
            </QueryState>
        </Box>
    );
};
