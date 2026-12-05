// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Alert, Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useCommandRunner } from '../../../Design/useCommandRunner';
import { SetSellMarketFees } from '../Fees/Fees';
import { SetObservedVendorPrice } from '../Vendor/Vendor';
import { SellFeeEvidence, SellPreferences } from './Preferences';

const formRow = { display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center' };
const maxCopper = 100_000_000_000;
const validInteger = (text: string, minimum: number, maximum: number) =>
    text.trim() !== '' && Number.isInteger(Number(text)) && Number(text) >= minimum && Number(text) <= maximum;
const validSource = (text: string) => text.trim().length > 0 && text.trim().length <= 120;

const Fees = ({ workspaceId, market, current }: { workspaceId: Guid; market: string; current?: SellFeeEvidence }) => {
    const [cut, setCut] = useState(current ? String(current.cutBasisPoints) : '');
    const [deposit, setDeposit] = useState(current?.depositCopper == null ? '' : String(current.depositCopper));
    const [source, setSource] = useState(current?.source ?? '');
    const [command] = SetSellMarketFees.use();
    const { busy, errors, succeeded, run } = useCommandRunner('Could not save the market fees.');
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
        <Typography variant='h3'>Auction fee scenario</Typography>
        <Typography variant='body2'>Enter the observed cut (500 basis points = 5%) and optionally a sourced flat deposit loss estimate per posted stack. A blank deposit leaves net proceeds unknown; 0 is an explicit no-loss scenario.</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label='Cut (basis points)' value={cut} onChange={event => setCut(event.target.value)} />
            <TextField size='small' type='number' label='Deposit loss (copper per stack)' value={deposit} onChange={event => setDeposit(event.target.value)} />
            <TextField size='small' label='Fee source' value={source} onChange={event => setSource(event.target.value)} />
            <Button disabled={busy || !valid} onClick={() => save(false)}>Save fees</Button>
            <Button disabled={busy || !current} onClick={() => save(true)}>Clear fees</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>Fee setting updated.</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

const VendorPrices = ({ workspaceId, market, preferences }: { workspaceId: Guid; market: string; preferences?: SellPreferences }) => {
    const [item, setItem] = useState('');
    const [price, setPrice] = useState('');
    const [source, setSource] = useState('');
    const [command] = SetObservedVendorPrice.use();
    const { busy, errors, succeeded, run } = useCommandRunner('Could not save vendor price evidence.');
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
        <Typography variant='h3'>Observed vendor sale value</Typography>
        <Typography variant='body2'>Only enter a real, verified in-game amount the vendor pays you per item, not the price to buy it or a fixture catalog value. Record where you observed it.</Typography>
        <Box sx={formRow}>
            <TextField size='small' type='number' label='Vendor item ID' value={item} onChange={event => {
                const value = event.target.value;
                const known = current.find(row => row.itemId === Number(value));
                setItem(value); setPrice(known ? String(known.unitCopper) : ''); setSource(known?.source ?? '');
            }} />
            <TextField size='small' type='number' label='Vendor copper per item' value={price} onChange={event => setPrice(event.target.value)} />
            <TextField size='small' label='In-game vendor source' value={source} onChange={event => setSource(event.target.value)} />
            <Button disabled={busy || !valid} onClick={() => save(false)}>Record vendor value</Button>
            <Button disabled={busy || !current.some(row => row.itemId === Number(item))} onClick={() => save(true)}>Clear value</Button>
        </Box>
        {succeeded && <Typography variant='body2' role='status'>Vendor value updated.</Typography>}
        {errors.map(error => <Alert key={error} severity='error'>{error}</Alert>)}
    </Box>;
};

export const SellMarketEvidence = ({ workspaceId, marketKeys, preferences }: {
    workspaceId: Guid; marketKeys: string[]; preferences?: SellPreferences;
}) => {
    const [selection, setSelection] = useState('');
    const markets = [...new Set([...marketKeys, ...(preferences?.fees ?? []).map(row => row.market), ...(preferences?.vendorPrices ?? []).map(row => row.market)])].sort();
    const market = markets.includes(selection) ? selection : markets[0];
    if (!market) return <Typography variant='body2'>Import holdings with a known region, ruleset and faction to record prices and fees for that market.</Typography>;
    return <Box sx={{ display: 'grid', gap: 2 }}>
        <TextField select size='small' label='Evidence market' value={market} onChange={event => setSelection(event.target.value)} sx={{ maxWidth: 320 }}>
            {markets.map(key => <MenuItem value={key} key={key}>{key}</MenuItem>)}
        </TextField>
        <Fees key={`fees:${market}`} workspaceId={workspaceId} market={market} current={preferences?.fees.find(row => row.market === market)} />
        <VendorPrices key={`vendor:${market}`} workspaceId={workspaceId} market={market} preferences={preferences} />
    </Box>;
};
