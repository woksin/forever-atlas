// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { formatPrice, formatQuantity } from '../../marketFormat';
import { parseSaleFeeBasisPoints, parseScenarioPrice, simulateInvestment } from './simulateInvestment';

const initialDraft = { budget: '', downside: '', base: '', upside: '', expenses: '0', saleFee: '0' };
const fields: ReadonlyArray<{ name: keyof typeof initialDraft; label: string; error?: string }> = [
    { name: 'budget', label: 'Budget', error: 'Enter a positive budget, such as 1g 20s.' },
    { name: 'downside', label: 'Downside exit per unit' },
    { name: 'base', label: 'Base exit per unit' },
    { name: 'upside', label: 'Upside exit per unit' },
    { name: 'expenses', label: 'Fixed expenses (total)' },
    { name: 'saleFee', label: 'Selling fee (%)', error: 'Use 0–100, with at most two decimals.' },
];

interface ScenarioFieldProps {
    label: string;
    value: string;
    onChange: (value: string) => void;
    invalid: boolean;
    error?: string;
}

const ScenarioField = ({ label, value, onChange, invalid, error }: ScenarioFieldProps) => (
    <TextField
        size='small'
        label={label}
        value={value}
        onChange={event => onChange(event.target.value)}
        required
        error={invalid}
        helperText={invalid ? error ?? 'Enter 0 or a price such as 1g 20s.' : undefined}
        slotProps={{ htmlInput: { maxLength: 40 } }}
    />
);

const ScenarioResults = ({ simulation }: { simulation: ReturnType<typeof simulateInvestment> }) => {
    if (!simulation.ok) return <Alert severity='warning'>{simulation.problem}</Alert>;

    return (
        <>
            <Typography variant='body2' role='status'>
                Quantity: {formatQuantity(simulation.quantity)} · Purchase cost: {formatPrice(simulation.purchaseCopper)} ·
                {' '}Fixed expenses: {formatPrice(simulation.expenseCopper)} · Unspent budget: {formatPrice(simulation.unspentCopper)}
            </Typography>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Manual investment outcomes'>
                    <TableHead>
                        <TableRow>
                            <TableCell>Case</TableCell>
                            <TableCell align='right'>Exit per unit</TableCell>
                            <TableCell align='right'>Gross proceeds</TableCell>
                            <TableCell align='right'>Selling fee</TableCell>
                            <TableCell align='right'>Net gain / loss</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {simulation.outcomes.map(outcome => (
                            <TableRow key={outcome.label}>
                                <TableCell component='th' scope='row'>{outcome.label}</TableCell>
                                <TableCell align='right'>{formatPrice(outcome.exitCopper)}</TableCell>
                                <TableCell align='right'>{formatPrice(outcome.grossCopper)}</TableCell>
                                <TableCell align='right'>{formatPrice(outcome.feeCopper)}</TableCell>
                                <TableCell align='right'>{outcome.netCopper > 0 ? '+' : ''}{formatPrice(outcome.netCopper)}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
        </>
    );
};

export const ScenarioCalculator = ({ entryCopper }: { entryCopper: number }) => {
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
            <Typography variant='body2' color='text.secondary'>
                Enter a budget and all three exit prices in copper or as gold, silver and copper (e.g. 1g 20s).
                A 0c exit models no recovery. This assumes every unit can be bought at the ask and exited at your price;
                it does not model market depth or sale likelihood.
            </Typography>
            <Typography variant='body2' color='text.secondary'>
                Fixed expenses are reserved from the budget before buying. The selling fee is a share of gross proceeds,
                rounded up to whole copper for each case. Enter 0 to omit a cost; no auction fees or deposits are assumed for you.
            </Typography>
            <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))', md: 'repeat(3, minmax(0, 1fr))' }, gap: 1.5 }}>
                {fields.map(field => (
                    <ScenarioField key={field.name} label={field.label} value={draft[field.name]}
                        onChange={value => setDraft(previous => ({ ...previous, [field.name]: value }))}
                        invalid={draft[field.name] !== '' && amounts[field.name] === undefined}
                        error={field.error} />
                ))}
            </Box>
            {simulation && <ScenarioResults simulation={simulation} />}
        </>
    );
};
