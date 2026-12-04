// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { MenuItem, TextField } from '@mui/material';
import { MarketOption } from './MarketOption';

export interface MarketSelectorProps {
    markets: MarketOption[];
    selected?: MarketOption;
    onSelect: (key: string) => void;
}

/** Chooses the single market scope shown. Region, ruleset and house are always spelled out. */
export const MarketSelector = ({ markets, selected, onSelect }: MarketSelectorProps) => (
    <TextField
        select
        size='small'
        label='Market (region · ruleset · house)'
        value={selected?.key ?? ''}
        onChange={event => onSelect(event.target.value)}
        sx={{ minWidth: 280 }}
    >
        {markets.map(market => (
            <MenuItem key={market.key} value={market.key}>{market.label}{market.isFixture ? ' — fixture' : ''}</MenuItem>
        ))}
    </TextField>
);
