// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { stackedFormSx } from '../../../Design/responsive';
import { useSellLabels } from '../useSellLabels';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { SetSellMarketFees } from '../Fees/Fees';
import { SetObservedVendorPrice } from '../Vendor/Vendor';
import { SellFeeEvidence, SellPreferences } from './Preferences';

const formRow = { display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center', ...stackedFormSx };
const maxCopper = 100_000_000_000;
const validInteger = (text: string, minimum: number, maximum: number) =>
    text.trim() !== '' && Number.isInteger(Number(text)) && Number(text) >= minimum && Number(text) <= maximum;
const validSource = (text: string) => text.trim().length > 0 && text.trim().length <= 120;

const Fees = ({ workspaceId, market, current }: { workspaceId: Guid; market: string; current?: SellFeeEvidence }) => {
    const { text } = useSellLabels();
    const [cut, setCut] = useState(current ? String(current.cutBasisPoints) : '');
    const [deposit, setDeposit] = useState(current?.depositCopper == null ? '' : String(current.depositCopper));
    const [source, setSource] = useState(current?.source ?? '');
    const [command] = SetSellMarketFees.use();
    const { busy, errors, succeeded, run } = useCommandRunner(text.evidence.fees.failure);
    const valid = validInteger(cut, 0, 10000) && (!deposit.trim() || validInteger(deposit, 0, maxCopper)) && validSource(source);
    const save = (remove: boolean) => run(() => {
        command.workspaceId = workspaceId;
        command.market = market;
        command.cutBasisPoints = (remove ? undefined : Number(cut)) as never;
        command.depositCopper = (remove || !deposit.trim() ? undefined : Number(deposit)) as never;
        command.source = remove ? '' : source;
        return command.execute();
    });
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h3'>{text.evidence.fees.title}</Typography>
        <Typography variant='body2'>{text.evidence.fees.note}</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label={text.evidence.fees.cut} value={cut} onChange={event => setCut(event.target.value)} />
            <TextField size='small' type='number' label={text.evidence.fees.deposit} value={deposit} onChange={event => setDeposit(event.target.value)} />
            <TextField size='small' label={text.evidence.fees.source} value={source} onChange={event => setSource(event.target.value)} />
            <Button disabled={busy || !valid} onClick={() => save(false)}>{text.evidence.fees.save}</Button>
            <Button disabled={busy || !current} onClick={() => save(true)}>{text.evidence.fees.clear}</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>{text.evidence.fees.updated}</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

const VendorPrices = ({ workspaceId, market, preferences }: { workspaceId: Guid; market: string; preferences?: SellPreferences }) => {
    const { text } = useSellLabels();
    const [item, setItem] = useState('');
    const [price, setPrice] = useState('');
    const [source, setSource] = useState('');
    const [command] = SetObservedVendorPrice.use();
    const { busy, errors, succeeded, run } = useCommandRunner(text.evidence.vendor.failure);
    const current = preferences?.vendorPrices.filter(row => row.market === market) ?? [];
    const valid = validInteger(item, 1, 2147483647) && validInteger(price, 1, maxCopper) && validSource(source);
    const save = (remove: boolean) => run(() => {
        command.workspaceId = workspaceId;
        command.market = market;
        command.itemId = Number(item);
        command.unitCopper = (remove ? undefined : Number(price)) as never;
        command.source = remove ? '' : source;
        return command.execute();
    });
    return <Box sx={{ display: 'grid', gap: 1 }}>
        <Typography variant='h3'>{text.evidence.vendor.title}</Typography>
        <Typography variant='body2'>{text.evidence.vendor.note}</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label={text.evidence.vendor.itemId} value={item} onChange={event => {
                const value = event.target.value;
                const known = current.find(row => row.itemId === Number(value));
                setItem(value); setPrice(known ? String(known.unitCopper) : ''); setSource(known?.source ?? '');
            }} />
            <TextField size='small' type='number' label={text.evidence.vendor.price} value={price} onChange={event => setPrice(event.target.value)} />
            <TextField size='small' label={text.evidence.vendor.source} value={source} onChange={event => setSource(event.target.value)} />
            <Button disabled={busy || !valid} onClick={() => save(false)}>{text.evidence.vendor.record}</Button>
            <Button disabled={busy || !current.some(row => row.itemId === Number(item))} onClick={() => save(true)}>{text.evidence.vendor.clear}</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>{text.evidence.vendor.updated}</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

export const SellMarketEvidence = ({ workspaceId, marketKeys, preferences }: {
    workspaceId: Guid; marketKeys: string[]; preferences?: SellPreferences;
}) => {
    const { text } = useSellLabels();
    const [selection, setSelection] = useState('');
    const markets = [...new Set([...marketKeys, ...(preferences?.fees ?? []).map(row => row.market), ...(preferences?.vendorPrices ?? []).map(row => row.market)])].sort();
    const market = markets.includes(selection) ? selection : markets[0];
    if (!market) return <Typography variant='body2'>{text.evidence.noMarket}</Typography>;
    return <Box sx={{ display: 'grid', gap: 2 }}>
        <TextField select size='small' label={text.evidence.market} value={market} onChange={event => setSelection(event.target.value)} sx={{ maxWidth: { sm: 320 } }}>
            {markets.map(key => <MenuItem value={key} key={key}>{key}</MenuItem>)}
        </TextField>
        <Fees key={`fees:${market}`} workspaceId={workspaceId} market={market} current={preferences?.fees.find(row => row.market === market)} />
        <VendorPrices key={`vendor:${market}`} workspaceId={workspaceId} market={market} preferences={preferences} />
    </Box>;
};
