// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useState } from 'react';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { AuctionFeeAssumptions, SetAuctionFeeAssumptions } from './Assumptions';
import { auctionAssumptionText } from './auctionAssumptionText';

const models = ['vendor-value', 'flat', 'none'] as const;
const percent = (value: string) => /^\d+(?:[.,]\d{1,2})?$/.test(value) && Number(value.replace(',', '.')) <= 100;
const basisPoints = (value: string) => Math.round(Number(value.replace(',', '.')) * 100);

export const AuctionAssumptionsEditor = ({ workspaceId, current }: { workspaceId: Guid; current?: AuctionFeeAssumptions }) => {
    const text = useTranslation(auctionAssumptionText);
    const [cut, setCut] = useState(String((current?.cutBasisPoints ?? 500) / 100));
    const [model, setModel] = useState(current?.depositModel ?? 'vendor-value');
    const [rate, setRate] = useState(String((current?.depositBasisPoints ?? 1500) / 100));
    const [flat, setFlat] = useState(String(current?.flatDepositCopper ?? 0));
    const [command] = SetAuctionFeeAssumptions.use();
    const { busy, errors, succeeded, run } = useCommandRunner(text.failure);
    const valid = percent(cut) && (model !== 'vendor-value' || percent(rate)) &&
        (model !== 'flat' || /^\d+$/.test(flat) && Number(flat) <= 100_000_000_000);
    const save = () => run(() => {
        command.workspaceId = workspaceId;
        command.cutBasisPoints = basisPoints(cut);
        command.depositModel = model;
        command.depositBasisPoints = model === 'vendor-value' ? basisPoints(rate) : 0;
        command.flatDepositCopper = model === 'flat' ? Number(flat) : 0;
        return command.execute();
    });
    return <Stack spacing={1}>
        <Typography variant='h3'>{text.title}</Typography>
        <Typography variant='body2'>{text.label}. {text.help}</Typography>
        <Stack spacing={1} direction={{ xs: 'column', sm: 'row' }}>
            <TextField size='small' label={text.cut} value={cut} onChange={event => setCut(event.target.value)} />
            <TextField select size='small' label={text.model} value={model} onChange={event => setModel(event.target.value)}>
                {models.map(value => <MenuItem key={value} value={value}>{text.models[value]}</MenuItem>)}
            </TextField>
            {model === 'vendor-value' && <TextField size='small' label={text.vendorPercent} value={rate} onChange={event => setRate(event.target.value)} />}
            {model === 'flat' && <TextField size='small' label={text.copper} value={flat} onChange={event => setFlat(event.target.value)} />}
            <Button disabled={busy || !valid} onClick={save}>{text.save}</Button>
        </Stack>
        {succeeded && <Typography role='status' variant='body2'>{text.saved}</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Stack>;
};
