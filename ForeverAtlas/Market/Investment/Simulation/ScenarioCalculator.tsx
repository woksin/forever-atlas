// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { LabeledTextInput } from '../../../Design/LabeledTextInput';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { useMarketFormat } from '../../useMarketFormat';
import { investmentText } from '../investmentText';
import { parseSaleFeeBasisPoints, parseScenarioPrice, simulateInvestment } from './simulateInvestment';
import './investment.css';

const initialDraft = { budget: '', downside: '', base: '', upside: '', expenses: '0', saleFee: '0' };
const fieldNames = ['budget', 'downside', 'base', 'upside', 'expenses', 'saleFee'] as const;

interface ScenarioFieldProps {
    label: string;
    value: string;
    onChange: (value: string) => void;
    invalid: boolean;
    error?: string;
}

const ScenarioField = ({ label, value, onChange, invalid, error }: ScenarioFieldProps) => (
    <LabeledTextInput
        label={label}
        value={value}
        onChange={onChange}
        required
        error={invalid ? error : undefined}
        maxLength={40}
    />
);

const ScenarioResults = ({ simulation }: { simulation: ReturnType<typeof simulateInvestment> }) => {
    const { calculator: text } = useTranslation(investmentText);
    const { format, price: formatPrice, quantity: formatQuantity } = useMarketFormat();
    if (!simulation.ok) return <div role='alert'><Message severity='warn' text={text.problems[simulation.problem]} live={false} /></div>;

    return (
        <>
            <p className='investment-text' role='status'>
                {format.fill(text.summary, {
                    quantity: formatQuantity(simulation.quantity), purchase: formatPrice(simulation.purchaseCopper),
                    expenses: formatPrice(simulation.expenseCopper), unspent: formatPrice(simulation.unspentCopper),
                })}
            </p>
            <NativeCardTable aria-label={text.tableLabel} layout='scroll'>
                <thead>
                    <tr>
                        <th scope='col'>{text.headings.case}</th>
                        <th scope='col' className='investment-align-end'>{text.headings.exit}</th>
                        <th scope='col' className='investment-align-end'>{text.headings.gross}</th>
                        <th scope='col' className='investment-align-end'>{text.headings.fee}</th>
                        <th scope='col' className='investment-align-end'>{text.headings.net}</th>
                    </tr>
                </thead>
                <tbody>
                    {simulation.outcomes.map(outcome => (
                        <tr key={outcome.label}>
                            <th scope='row'>{text.cases[outcome.label]}</th>
                            <td className='investment-align-end'>{formatPrice(outcome.exitCopper)}</td>
                            <td className='investment-align-end'>{formatPrice(outcome.grossCopper)}</td>
                            <td className='investment-align-end'>{formatPrice(outcome.feeCopper)}</td>
                            <td className='investment-align-end'>{outcome.netCopper > 0 ? '+' : ''}{formatPrice(outcome.netCopper)}</td>
                        </tr>
                    ))}
                </tbody>
            </NativeCardTable>
        </>
    );
};

export const ScenarioCalculator = ({ entryCopper }: { entryCopper: number }) => {
    const { calculator: text } = useTranslation(investmentText);
    const [draft, setDraft] = useState(initialDraft);
    const budget = parseScenarioPrice(draft.budget, 1);
    const downside = parseScenarioPrice(draft.downside, 0);
    const base = parseScenarioPrice(draft.base, 0);
    const upside = parseScenarioPrice(draft.upside, 0);
    const expenses = parseScenarioPrice(draft.expenses, 0);
    const saleFee = parseSaleFeeBasisPoints(draft.saleFee);
    const amounts = { budget, downside, base, upside, expenses, saleFee };
    const simulation = budget !== undefined && downside !== undefined && base !== undefined && upside !== undefined
        && expenses !== undefined && saleFee !== undefined
        ? simulateInvestment(entryCopper, { budgetCopper: budget, expenseCopper: expenses, feeBasisPoints: saleFee }, { downside, base, upside })
        : undefined;

    return (
        <>
            <p className='investment-text investment-muted'>{text.inputsNote}</p>
            <p className='investment-text investment-muted'>{text.costsNote}</p>
            <div role='group' aria-label={text.inputs} className='investment-inputs'>
                {fieldNames.map(name => (
                    <ScenarioField key={name} label={text.fields[name]} value={draft[name]}
                        onChange={value => setDraft(previous => ({ ...previous, [name]: value }))}
                        invalid={draft[name] !== '' && amounts[name] === undefined}
                        error={name === 'budget' ? text.budgetInvalid : name === 'saleFee' ? text.saleFeeInvalid : text.priceInvalid} />
                ))}
            </div>
            {simulation && <ScenarioResults simulation={simulation} />}
        </>
    );
};
