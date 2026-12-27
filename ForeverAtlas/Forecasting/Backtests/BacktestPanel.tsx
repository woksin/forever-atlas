// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { Button, Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { BacktestPanelViewModel } from './BacktestPanelViewModel';
import { RequestBacktest } from './Requesting/Requesting';
import { BacktestRun, BacktestsInWorkspace } from './Listing/Listing';
import { CancelBacktest } from './Cancelling/Cancelling';
import { BacktestStatus } from './Listing/BacktestStatus';
import { ForecastSeries } from '../Baselines/Viewing/Viewing';
import { SeriesPicker } from '../Baselines/Viewing/SeriesPicker';
import { ForecastHorizon } from '../ForecastHorizon';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { NaiveVerdict } from '../Baselines/NaiveVerdict';
import { forecastingText } from '../forecastingText';
import { useForecastLabels } from '../useForecastLabels';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { formatInstant, parseUtcInput } from '../../Content/labels';
import { QueryState } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { formatRange } from '../../Design/evidence';
import '../forecastTable.css';
import './BacktestPanel.css';
import '../../Agenda/agenda.css';

const toInput = (date: Date) => date.toISOString().slice(0, 16);

const UtcField = ({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) => {
    const id = useId();
    return <div className='backtest-panel__field'>
        <label htmlFor={id}>{label}</label>
        <input id={id} type='datetime-local' value={value} onChange={event => onChange(event.target.value)} />
    </div>;
};

/** Request a walk-forward backtest and see every run, including failed ones. */
export const BacktestPanel = withViewModel<BacktestPanelViewModel>(BacktestPanelViewModel, ({ viewModel }) => {
    const { backtest, common } = useTranslation(forecastingText);
    const format = useMessageFormat();
    const { failureLabels, horizonLabels, percent, statusLabels, verdictLabels } = useForecastLabels();
    const instant = (value: Date | string | null | undefined) => value == null ? common.unknown : formatInstant(value);
    const { selected } = useSelectedWorkspace();
    const [command] = RequestBacktest.use();
    const [cancelCommand] = CancelBacktest.use();
    const [chosen, setChosen] = useState<ForecastSeries>();
    const [horizon, setHorizon] = useState<ForecastHorizon>(ForecastHorizon.oneDay);
    const [from, setFrom] = useState(toInput(new Date(Date.now() - 14 * 86400_000)));
    const [to, setTo] = useState(toInput(new Date()));
    const [runs] = BacktestsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        const start = parseUtcInput(from);
        const end = parseUtcInput(to);
        if (!selected || !chosen || !start || !end) return;
        command.workspaceId = selected.id;
        command.market = chosen.market as never;
        command.items = [chosen.item] as never;
        command.horizon = horizon;
        command.from = start;
        command.to = end;
        await viewModel.request(command, backtest.requestFailed);
    };

    const cancel = async (run: BacktestRun) => {
        if (!selected || viewModel.cancelling) return;
        cancelCommand.workspaceId = selected.id;
        cancelCommand.backtestId = run.id;
        await viewModel.cancel(cancelCommand, backtest.cancelFailed);
    };

    const sorted = [...runs.data].sort((a, b) => new Date(b.requestedAt).getTime() - new Date(a.requestedAt).getTime());

    return (
        <div className='backtest-panel'>
            <div role='alert'><Message severity='info' text={backtest.intro} live={false} /></div>
            {viewModel.cancelError && <Message severity='error' text={backtest.cancelFailed} />}
            <form className='backtest-panel__form' onSubmit={submit}>
                <SeriesPicker chosen={chosen} onChoose={setChosen} />
                <LabeledDropdown label={common.horizon} value={String(horizon)} onChange={next => setHorizon(Number(next) as ForecastHorizon)} width='140px'
                    options={(Object.entries(horizonLabels) as [string, string][]).map(([value, label]) => ({ value, label }))} />
                <UtcField label={backtest.from} value={from} onChange={setFrom} />
                <UtcField label={backtest.to} value={to} onChange={setTo} />
                <Button type='submit' disabled={viewModel.busy || !selected || !chosen}>{viewModel.busy ? backtest.running : backtest.run}</Button>
            </form>
            {viewModel.error && <Message severity='error' text={viewModel.error} />}
            <QueryState isReady={runs.isReady} isPerforming={runs.isPerforming} hasData={runs.hasData} isAuthorized={runs.isAuthorized} isSuccess={runs.isSuccess} isEmpty={sorted.length === 0} emptyMessage={backtest.empty}>
                {sorted.map(run => (
                    <Surface key={run.id.toString()} as='div' className='backtest-panel__run agenda-panel'>
                        <div className='backtest-panel__row'>
                            <Tag severity={run.status === BacktestStatus.failed ? 'danger' : run.status === BacktestStatus.completed ? 'success' : 'secondary'} value={statusLabels[run.status]} />
                            {run.status === BacktestStatus.requested && <Button type='button' variant='ghost' size='small' disabled={viewModel.cancelling} onClick={() => void cancel(run)}>{backtest.cancel}</Button>}
                            {run.isFixture && <Tag severity='warn' value={common.fixtureData} />}
                            <p className='backtest-panel__text'>{format.fill(backtest.summary, { horizon: horizonLabels[run.horizon], range: formatRange(instant(run.from), instant(run.to), format.locale), items: [...run.items].join(', '), requested: instant(run.requestedAt) })}</p>
                        </div>
                        <p className='backtest-panel__text backtest-panel__text--secondary'>{format.fill(backtest.source, { source: run.sourceLabel ?? (chosen?.market === run.market ? chosen.marketName : run.market) })}</p>
                        {run.status === BacktestStatus.failed && run.failureReason != null && <div role='alert'><Message severity='warn' text={failureLabels[run.failureReason]} live={false} /></div>}
                        {run.status === BacktestStatus.completed && (
                            <div className='forecast-scroll'>
                                <table className='forecast-table' aria-label={backtest.metricsAria}>
                                    <thead>
                                        <tr>{backtest.headings.map(h => <th scope='col' key={h}>{h}</th>)}</tr>
                                    </thead>
                                    <tbody>
                                        {[...run.modelSummaries].map(m => {
                                            const verdict = m.isBaseline ? NaiveVerdict.baseline
                                                : m.seriesWithVerdict === 0 ? NaiveVerdict.notEvaluated
                                                    : m.seriesBeatingNaive === m.seriesWithVerdict ? NaiveVerdict.beatsNaive : NaiveVerdict.noBetterThanNaive;
                                            return (
                                                <tr key={m.modelId}>
                                                    <td>{m.modelName}</td>
                                                    <td>{m.evaluated}</td>
                                                    <td>{m.seriesBeatingNaive} / {m.seriesWithVerdict}</td>
                                                    <td>{percent(m.meanRelativeError)}</td>
                                                    <td>{percent(m.naiveMeanRelativeError)}</td>
                                                    <td>{percent(m.intervalCoverage)}</td>
                                                    <td>{verdictLabels[verdict]}</td>
                                                </tr>
                                            );
                                        })}
                                    </tbody>
                                </table>
                            </div>
                        )}
                        {run.status === BacktestStatus.completed && [...run.itemResults].map(r => (
                            <span key={r.item.toString()} className='backtest-panel__caption'>
                                {r.historyFound
                                    ? format.fill(backtest.itemResult, { item: r.itemName, evaluated: r.evaluated, cutoffs: r.cutoffs, short: r.insufficientHistory, stale: r.staleData, none: r.noObservations, missing: r.missingRealized })
                                        + (r.aggregatedObservations ? format.fill(backtest.itemAggregated, { aggregated: r.aggregatedObservations }) : '')
                                    : format.fill(backtest.itemNoHistory, { item: r.itemName })}
                            </span>
                        ))}
                    </Surface>
                ))}
            </QueryState>
        </div>
    );
});
