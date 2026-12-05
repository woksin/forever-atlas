// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { Box, Button, MenuItem, TextField, Typography } from '@mui/material';
import { Link } from 'react-router-dom';
import { AvailableSeries } from '../Forecasting/Baselines/Viewing/Viewing';
import { AllPriceBaskets } from '../Forecasting/Index/PriceBaskets/Listing/Listing';
import { InflationIndexPanel } from '../Forecasting/Index/PriceBaskets/InflationIndexPanel';
import { PriceBasketForm } from '../Forecasting/Index/PriceBaskets/PriceBasketForm';
import { QueryState } from '../Design/QueryState';

/** Fixed-basket inflation index per market, with the basket definition and its versions. */
export const MarketIndexPage = () => {
    const [series] = AvailableSeries.use();
    const [baskets] = AllPriceBaskets.use();
    const [pick, setPick] = useState('');
    const [mode, setMode] = useState<'view' | 'define' | 'version'>('view');
    const list = [...baskets.data];
    const chosen = list.find(b => b.id.toString() === pick) ?? list[0];

    return (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
                <Typography variant='h5' component='h1'>Market index</Typography>
                <Button component={Link} to='/market' size='small'>Back to market</Button>
            </Box>
            <Typography variant='body2' color='text.secondary'>
                A fixed basket of items priced against a base period. Built from retained asking prices, so it describes what sellers asked, not what was paid.
            </Typography>
            <QueryState isPerforming={baskets.isPerforming || series.isPerforming} hasData={baskets.hasData && series.hasData} isAuthorized={baskets.isAuthorized && series.isAuthorized} isSuccess={baskets.isSuccess && series.isSuccess}>
                <Box sx={{ display: 'flex', gap: 1.5, flexWrap: 'wrap', alignItems: 'center' }}>
                    {list.length > 0 && (
                        <TextField select size='small' label='Basket' value={chosen?.id.toString() ?? ''} onChange={e => { setPick(e.target.value); setMode('view'); }} sx={{ minWidth: 240 }}>
                            {list.map(b => <MenuItem key={b.id.toString()} value={b.id.toString()}>{b.name}</MenuItem>)}
                        </TextField>
                    )}
                    <Button variant='outlined' size='small' onClick={() => setMode('define')}>Define a basket</Button>
                    {chosen && <Button variant='outlined' size='small' onClick={() => setMode('version')}>New version of this basket</Button>}
                </Box>
                {mode === 'define' && <PriceBasketForm key='new' series={[...series.data]} onSaved={() => setMode('view')} />}
                {mode === 'version' && chosen && <PriceBasketForm key={`${chosen.id}-${chosen.latestVersion}`} series={[...series.data]} basket={chosen} onSaved={() => setMode('view')} />}
                {mode === 'view' && (chosen
                    ? <InflationIndexPanel key={chosen.id.toString()} basket={chosen} series={[...series.data]} />
                    : <Typography color='text.secondary'>No basket has been defined yet.</Typography>)}
            </QueryState>
        </Box>
    );
};
