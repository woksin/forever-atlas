// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { scrollTableSx } from '../../../Design/responsive';
import { useMarketFormat } from '../../useMarketFormat';
import { investmentText } from '../investmentText';
import { parseSaleFeeBasisPoints, parseScenarioPrice, simulateInvestment } from './simulateInvestment';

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
    <TextField
        size='small'
        label={label}
        value={value}
        onChange={event => onChange(event.target.value)}
        required
        error={invalid}
        helperText={invalid ? error : undefined}
        slotProps={{ htmlInput: { maxLength: 40 } }}
    />
);

const ScenarioResults = ({ simulation }: { simulation: ReturnType<typeof simulateInvestment> }) => {
    const { calculator: text } = useTranslation(investmentText);
    const { format, price: formatPrice, quantity: formatQuantity } = useMarketFormat();
    if (!simulation.ok) return <Alert severity='warning'>{text.problems[simulation.problem]}</Alert>;

    return (
        <>
            <Typography variant='body2' role='status'>
                {format.fill(text.summary, {
                    quantity: formatQuantity(simulation.quantity), purchase: formatPrice(simulation.purchaseCopper),
                    expenses: formatPrice(simulation.expenseCopper), unspent: formatPrice(simulation.unspentCopper),
                })}
            </Typography>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label={text.tableLabel} sx={scrollTableSx}>
                    <TableHead>
                        <TableRow>
                            <TableCell>{text.headings.case}</TableCell>
                            <TableCell align='right'>{text.headings.exit}</TableCell>
                            <TableCell align='right'>{text.headings.gross}</TableCell>
                            <TableCell align='right'>{text.headings.fee}</TableCell>
                            <TableCell align='right'>{text.headings.net}</TableCell>
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {simulation.outcomes.map(outcome => (
                            <TableRow key={outcome.label}>
                                <TableCell component='th' scope='row'>{text.cases[outcome.label]}</TableCell>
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
            <Typography variant='body2' color='text.secondary'>{text.inputsNote}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.costsNote}</Typography>
            <Box role='group' aria-label={text.inputs} sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, minmax(0, 1fr))', md: 'repeat(3, minmax(0, 1fr))' }, gap: 1.5 }}>
                {fieldNames.map(name => (
                    <ScenarioField key={name} label={text.fields[name]} value={draft[name]}
                        onChange={value => setDraft(previous => ({ ...previous, [name]: value }))}
                        invalid={draft[name] !== '' && amounts[name] === undefined}
                        error={name === 'budget' ? text.budgetInvalid : name === 'saleFee' ? text.saleFeeInvalid : text.priceInvalid} />
                ))}
            </Box>
            {simulation && <ScenarioResults simulation={simulation} />}
        </>
    );
};
