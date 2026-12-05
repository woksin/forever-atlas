import { useState } from 'react';
import { Alert, Box, Paper, Table, TableBody, TableCell, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { formatCopper } from '../../../Design/format';
import { formatInstant } from '../../../Content/labels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { parseSaleFeeBasisPoints, parseScenarioPrice, simulateInvestment } from '../../../Market/Investment/Simulation/simulateInvestment';
import { scenarioText } from '../../scenarioText';
import { IndexPoint } from './InflationIndexCalculator';

export const BasketSimulation = ({ points, computedAt }: { points: IndexPoint[]; computedAt: Date }) => {
    const text = useTranslation(scenarioText);
    const format = useMessageFormat();
    const [shock, setShock] = useState('10');
    const [budget, setBudget] = useState('100');
    const [cut, setCut] = useState('');
    const [deposit, setDeposit] = useState('');
    const [failed, setFailed] = useState('0');
    const today = new Date(computedAt).toISOString().slice(0, 10);
    const entry = points.filter(point => new Date(point.day).toISOString().slice(0, 10) < today).at(-1);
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
        <Paper variant='outlined' sx={{ p: 2, display: 'grid', gap: 1 }}>
            <Typography variant='h6' component='h2'>{text.indexTitle}</Typography>
            <Typography variant='body2'>{text.assumptions}</Typography>
            <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <TextField size='small' label={text.shock} type='number' value={shock} onChange={event => setShock(event.target.value)} />
                <TextField size='small' label={text.budget} type='number' value={budget} onChange={event => setBudget(event.target.value)} />
                <TextField size='small' label={text.saleCut} value={cut} onChange={event => setCut(event.target.value)} />
                <TextField size='small' label={text.deposit} value={deposit} onChange={event => setDeposit(event.target.value)} />
                <TextField size='small' label={text.failed} type='number' value={failed} onChange={event => setFailed(event.target.value)} />
            </Box>
            {entry && <Typography variant='caption'>{format.fill(text.entry, { day: formatInstant(entry.day).slice(0, 10) })}</Typography>}
            {!entryCopper ? <Alert severity='info'>{text.noEntry}</Alert>
                : !cut.trim() || !deposit.trim() ? <Alert severity='info'>{text.feeHint}</Alert>
                : !simulated?.ok ? <Alert severity='warning'>{text.invalid}</Alert>
                : <Typography variant='body2'>{format.fill(text.rowCount, { count: quantity, price: money(entryCopper) })}{' '}
                    {breakEven !== undefined && Number.isSafeInteger(breakEven) ? format.fill(text.breakEven, { price: money(breakEven) }) : text.noBreakEven}</Typography>}
            {validShock && (entry?.value != null || simulated?.ok) && (
                <Box sx={{ overflowX: 'auto' }}>
                    <Table size='small' aria-label={text.indexTitle}>
                        <TableHead><TableRow>{[text.scenario, text.index, text.holdGold, text.holdItems, text.fee, text.lost].map(label => <TableCell key={label}>{label}</TableCell>)}</TableRow></TableHead>
                        <TableBody>
                            {[text.minus, text.flat, text.plus].map((label, index) => {
                                const outcome = simulated?.ok ? simulated.outcomes[index] : undefined;
                                return <TableRow key={label}>
                                    <TableCell component='th' scope='row'>{label}</TableCell>
                                    <TableCell>{entry?.value == null ? '—' : format.number(entry.value * factors[index], 1)}</TableCell>
                                    <TableCell>{budgetCopper === undefined ? '—' : money(budgetCopper)}</TableCell>
                                    <TableCell>{outcome && budgetCopper !== undefined ? money(budgetCopper + outcome.netCopper) : '—'}</TableCell>
                                    <TableCell>{outcome ? money(outcome.feeCopper) : '—'}</TableCell>
                                    <TableCell>{outcome ? money(lostCopper) : '—'}</TableCell>
                                </TableRow>;
                            })}
                        </TableBody>
                    </Table>
                </Box>
            )}
        </Paper>
    );
};
