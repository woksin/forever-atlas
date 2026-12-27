// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { NumberInput, Surface, TextInput } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { formatCopper } from '../../../Design/format';
import { formatInstant } from '../../../Content/labels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { parseSaleFeeBasisPoints, parseScenarioPrice, simulateInvestment } from '../../../Market/Investment/Simulation/simulateInvestment';
import { scenarioText } from '../../scenarioText';
import { IndexPoint } from './InflationIndexCalculator';
import '../../forecastTable.css';
import './BasketSimulation.css';
import '../../../Agenda/agenda.css';

/** A labeled number field over the text state the simulation parses: an empty or non-number entry is an empty string. */
const NumberField = ({ label, value, onChange }: { label: string; value: string; onChange: (value: string) => void }) => {
    const id = useId();
    const parsed = Number(value);
    return <div className='basket-simulation__field'>
        <label htmlFor={id}>{label}</label>
        <NumberInput id={id} value={value.trim() === '' || Number.isNaN(parsed) ? null : parsed} useGrouping={false} maximumFractionDigits={20}
            onChange={next => onChange(next === null ? '' : String(next))} />
    </div>;
};

export const BasketSimulation = ({ points, computedAt }: { points: IndexPoint[]; computedAt: Date }) => {
    const text = useTranslation(scenarioText);
    const format = useMessageFormat();
    const cutId = useId();
    const depositId = useId();
    const [shock, setShock] = useState('10');
    const [budget, setBudget] = useState('100');
    const [cut, setCut] = useState('');
    const [deposit, setDeposit] = useState('');
    const [failed, setFailed] = useState('0');
    const today = new Date(computedAt).toISOString().slice(0, 10);
    const previousPoints = points.filter(point => new Date(point.day).toISOString().slice(0, 10) < today);
    const entry = previousPoints[previousPoints.length - 1];
    const entryCopper = entry?.fullBasketCopper;
    const move = shock.trim() === '' ? NaN : Number(shock) / 100;
    const factors = [1 - move, 1, 1 + move];
    const validShock = move >= 0 && move <= 1;
    const money = (value: number) => formatCopper(value, format.locale);

    const budgetCopper = parseScenarioPrice(`${budget.trim()}g`, 1);
    const feeBasisPoints = parseSaleFeeBasisPoints(cut);
    const depositCopper = parseScenarioPrice(deposit, 0);
    const failures = /^\d{1,3}$/.test(failed.trim()) ? Number(failed) : NaN;
    const depositReserve = (depositCopper ?? 0) * (failures + 1);
    const quantity = budgetCopper && entryCopper && Number.isSafeInteger(depositReserve + entryCopper)
        ? Math.floor(budgetCopper / (entryCopper + depositReserve)) : 0;
    const lostCopper = (depositCopper ?? 0) * failures * quantity;
    const simulated = validShock && entryCopper && quantity > 0 && budgetCopper && depositCopper !== undefined && feeBasisPoints !== undefined &&
        Number.isSafeInteger(budgetCopper - quantity * entryCopper - lostCopper + quantity * Math.round(entryCopper * factors[2]))
        ? simulateInvestment(entryCopper, { budgetCopper: quantity * entryCopper + lostCopper, expenseCopper: lostCopper, feeBasisPoints },
            { downside: Math.round(entryCopper * factors[0]), base: entryCopper, upside: Math.round(entryCopper * factors[2]) })
        : undefined;

    const breakEven = entryCopper && feeBasisPoints !== undefined && feeBasisPoints < 10_000 && depositCopper !== undefined && Number.isFinite(failures)
        ? Math.ceil((entryCopper + depositCopper * failures) / (1 - feeBasisPoints / 10_000)) : undefined;

    return (
        <Surface as='section' className='basket-simulation agenda-panel'>
            <h2 className='basket-simulation__title'>{text.indexTitle}</h2>
            <p className='basket-simulation__text'>{text.assumptions}</p>
            <div className='basket-simulation__fields'>
                <NumberField label={text.shock} value={shock} onChange={setShock} />
                <NumberField label={text.budget} value={budget} onChange={setBudget} />
                <div className='basket-simulation__field'>
                    <label htmlFor={cutId}>{text.saleCut}</label>
                    <TextInput id={cutId} value={cut} onChange={setCut} />
                </div>
                <div className='basket-simulation__field'>
                    <label htmlFor={depositId}>{text.deposit}</label>
                    <TextInput id={depositId} value={deposit} onChange={setDeposit} />
                </div>
                <NumberField label={text.failed} value={failed} onChange={setFailed} />
            </div>
            {entry && <span className='basket-simulation__caption'>{format.fill(text.entry, { day: formatInstant(entry.day).slice(0, 10) })}</span>}
            {!entryCopper ? <div role='alert'><Message severity='info' text={text.noEntry} live={false} /></div>
                : !cut.trim() || !deposit.trim() ? <div role='alert'><Message severity='info' text={text.feeHint} live={false} /></div>
                : !simulated?.ok ? <div role='alert'><Message severity='warn' text={text.invalid} live={false} /></div>
                : <p className='basket-simulation__text'>{format.fill(text.rowCount, { count: quantity, price: money(entryCopper) })}{' '}
                    {breakEven !== undefined && Number.isSafeInteger(breakEven) ? format.fill(text.breakEven, { price: money(breakEven) }) : text.noBreakEven}</p>}
            {validShock && (entry?.value != null || simulated?.ok) && (
                <div className='forecast-scroll'>
                    <table className='forecast-table' aria-label={text.indexTitle}>
                        <thead><tr>{[text.scenario, text.index, text.holdGold, text.holdItems, text.fee, text.lost].map(label => <th scope='col' key={label}>{label}</th>)}</tr></thead>
                        <tbody>
                            {[text.minus, text.flat, text.plus].map((label, index) => {
                                const outcome = simulated?.ok ? simulated.outcomes[index] : undefined;
                                return <tr key={label}>
                                    <th scope='row'>{label}</th>
                                    <td>{entry?.value == null ? '—' : format.number(entry.value * factors[index], 1)}</td>
                                    <td>{budgetCopper === undefined ? '—' : money(budgetCopper)}</td>
                                    <td>{outcome && budgetCopper !== undefined ? money(budgetCopper + outcome.netCopper) : '—'}</td>
                                    <td>{outcome ? money(outcome.feeCopper) : '—'}</td>
                                    <td>{outcome ? money(lostCopper) : '—'}</td>
                                </tr>;
                            })}
                        </tbody>
                    </table>
                </div>
            )}
        </Surface>
    );
};
