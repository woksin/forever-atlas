// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { FormEvent, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, IconButton, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { DefinePriceBasket } from './Defining/Defining';
import { PriceBasket } from './Listing/Listing';
import { MissingDataPolicy } from './MissingDataPolicy';
import { forecastingText } from '../../forecastingText';
import { useForecastLabels } from '../../useForecastLabels';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ForecastSeries } from '../../Baselines/Viewing/Viewing';
import { formatInstant, parseUtcInput } from '../../../Content/labels';
import { runCommand } from '../../../Content/runCommand';
import { formatRange } from '../../../Design/evidence';

const maxItems = 20;

interface Row { item: string; weight: string }

const toInput = (date: Date) => new Date(date).toISOString().slice(0, 16);

interface PriceBasketFormProps {
    /** Series the basket items are chosen from; one entry per item. */
    series: ForecastSeries[];
    /** When set, saving publishes a new version of this basket instead of a new basket. */
    basket?: PriceBasket;
    onSaved: () => void;
}

/** Define a basket, or publish a new version of one. Published versions are never edited. */
export const PriceBasketForm = ({ series, basket, onSaved }: PriceBasketFormProps) => {
    const { basket: text } = useTranslation(forecastingText);
    const format = useMessageFormat();
    const { policyExplanations, policyLabels } = useForecastLabels();
    const latest = basket ? [...basket.versions].sort((a, b) => b.version - a.version)[0] : undefined;
    const [command] = DefinePriceBasket.use();
    const [name, setName] = useState(basket?.name ?? '');
    const [rows, setRows] = useState<Row[]>(latest ? [...latest.items].map(i => ({ item: i.item as unknown as string, weight: String(i.weight) })) : [{ item: '', weight: '1' }]);
    const [start, setStart] = useState(latest ? toInput(latest.basePeriodStart) : toInput(new Date(Date.now() - 14 * 86400_000)));
    const [end, setEnd] = useState(latest ? toInput(latest.basePeriodEnd) : toInput(new Date(Date.now() - 7 * 86400_000)));
    const [policy, setPolicy] = useState<MissingDataPolicy>(latest?.policy ?? MissingDataPolicy.excludeAndRenormalise);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string>();
    const items = [...new Map(series.map(s => [s.item as unknown as string, s])).values()];

    const update = (index: number, change: Partial<Row>) => setRows(rows.map((row, i) => (i === index ? { ...row, ...change } : row)));
    const weights = rows.map(r => Number(r.weight));
    const valid = name.trim() !== '' && rows.length > 0 && rows.every((r, i) => r.item !== '' && Number.isFinite(weights[i]) && weights[i] > 0)
        && new Set(rows.map(r => r.item)).size === rows.length && !!parseUtcInput(start) && !!parseUtcInput(end);

    const submit = async (event: FormEvent) => {
        event.preventDefault();
        const from = parseUtcInput(start);
        const to = parseUtcInput(end);
        if (!valid || !from || !to) return;
        setBusy(true);
        command.basketId = basket ? basket.id : Guid.parse(crypto.randomUUID());
        command.name = name.trim();
        command.items = rows.map((r, i) => ({ item: r.item, weight: weights[i] })) as never;
        command.basePeriodStart = from;
        command.basePeriodEnd = to;
        command.policy = policy;
        const failure = await runCommand(command, text.saveFailed);
        setError(failure);
        setBusy(false);
        if (!failure) onSaved();
    };

    return (
        <Box component='form' onSubmit={submit} sx={{ display: 'flex', flexDirection: 'column', gap: 1.5, maxWidth: 720 }}>
            <Typography variant='subtitle1' component='h3'>{basket ? format.fill(text.newVersion, { name: basket.name, latest: basket.latestVersion }) : text.define}</Typography>
            <TextField size='small' label={text.name} value={name} onChange={e => setName(e.target.value)} slotProps={{ htmlInput: { maxLength: 80 } }} />
            {rows.map((row, index) => (
                <Box key={index} sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
                    <TextField select size='small' label={format.fill(text.item, { index: index + 1 })} value={row.item} onChange={e => update(index, { item: e.target.value })} sx={{ minWidth: 260 }}>
                        {items.map(s => <MenuItem key={s.item as unknown as string} value={s.item as unknown as string}>{s.itemName}</MenuItem>)}
                    </TextField>
                    <TextField size='small' label={text.weight} type='number' value={row.weight} onChange={e => update(index, { weight: e.target.value })} slotProps={{ htmlInput: { min: 0, step: 'any' } }} sx={{ width: 120 }} />
                    <IconButton aria-label={format.fill(text.removeItem, { index: index + 1 })} disabled={rows.length === 1} onClick={() => setRows(rows.filter((_, i) => i !== index))}>×</IconButton>
                </Box>
            ))}
            <Box><Button size='small' disabled={rows.length >= maxItems} onClick={() => setRows([...rows, { item: '', weight: '1' }])}>{text.addItem}</Button></Box>
            <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap' }}>
                <TextField size='small' label={text.baseStart} type='datetime-local' value={start} onChange={e => setStart(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
                <TextField size='small' label={text.baseEnd} type='datetime-local' value={end} onChange={e => setEnd(e.target.value)} slotProps={{ inputLabel: { shrink: true } }} />
            </Box>
            <TextField select size='small' label={text.policy} value={policy} onChange={e => setPolicy(Number(e.target.value) as MissingDataPolicy)} helperText={policyExplanations[policy]}>
                {(Object.values(MissingDataPolicy).filter(v => typeof v === 'number') as MissingDataPolicy[]).map(value => <MenuItem key={value} value={value}>{policyLabels[value]}</MenuItem>)}
            </TextField>
            <Typography variant='caption' color='text.secondary'>
                {format.fill(text.note, { range: formatRange(formatInstant(parseUtcInput(start)), formatInstant(parseUtcInput(end)), format.locale), max: maxItems })}
            </Typography>
            {error && <Alert severity='error'>{error}</Alert>}
            <Box><Button type='submit' variant='contained' disabled={busy || !valid}>{busy ? text.saving : basket ? text.publishVersion : text.publishBasket}</Button></Box>
        </Box>
    );
};
