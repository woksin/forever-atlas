// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { LabeledDropdown } from '../Design/LabeledDropdown';
import { MarketOption } from './MarketOption';
import { useMarketFormat } from './useMarketFormat';

export interface MarketSelectorProps {
    markets: MarketOption[];
    selected?: MarketOption;
    onSelect: (key: string) => void;
}

/** Chooses the single market scope shown. Region, ruleset and house are always spelled out. */
export const MarketSelector = ({ markets, selected, onSelect }: MarketSelectorProps) => {
    const { text } = useMarketFormat();
    return (
        <LabeledDropdown
            label={text.selector.label}
            value={selected?.key ?? ''}
            onChange={onSelect}
            width='280px'
            options={markets.map(market => ({ value: market.key, label: `${market.label}${market.isFixture ? text.fixture.suffix : ''}` }))}
        />
    );
};
