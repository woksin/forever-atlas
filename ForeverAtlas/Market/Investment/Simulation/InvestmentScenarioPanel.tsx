// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Typography } from '@mui/material';
import { Freshness } from '../../Freshness';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import { ItemPrice } from '../../Prices/Current/Current';
import { formatDateTime, formatPrice, freshnessOf } from '../../marketFormat';
import { ScenarioCalculator } from './ScenarioCalculator';
import { isCopperAmount } from './simulateInvestment';

const ScenarioEntry = ({ price }: { price: ItemPrice }) => {
    const freshness = freshnessOf(price.observedAt);
    const hasProvenance = !!price.providerId?.trim() && freshness !== Freshness.Unknown;

    return (
        <>
            {hasProvenance && (
                <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
                    <Typography variant='body2' color='text.secondary'>
                        Market {price.marketKey} · source {price.providerId} ({price.factType}) · observed{' '}
                        <time dateTime={new Date(price.observedAt).toISOString()}>{formatDateTime(price.observedAt)}</time>
                    </Typography>
                    <FreshnessChip observedAt={price.observedAt} factType={price.factType} />
                    {price.isFixture && <FixtureChip />}
                </Box>
            )}
            {hasProvenance && isCopperAmount(price.askCopper, 1) ? (
                <>
                    <Typography variant='body2'>Entry reference: {formatPrice(price.askCopper)} per unit. Lowest listed ask, not a completed sale.</Typography>
                    {freshness === Freshness.Stale && <Alert severity='warning'>This ask is stale. Use it only as a historical reference, not a current quote.</Alert>}
                    <ScenarioCalculator entryCopper={price.askCopper} />
                </>
            ) : <Alert severity='info'>No usable asking price from the latest retained observation in this market. No scenario can be calculated.</Alert>}
        </>
    );
};

interface InvestmentScenarioPanelProps {
    price: ItemPrice;
    requestedMarket: string | null;
    isMarketSelectionFailed: boolean;
}

/** A local what-if based on one latest ask, not on forecast ranges or executed sales. */
export const InvestmentScenarioPanel = ({ price, requestedMarket, isMarketSelectionFailed }: InvestmentScenarioPanelProps) => {
    if (isMarketSelectionFailed) return null;
    if (requestedMarket !== null && requestedMarket !== price.marketKey) {
        return <Alert severity='warning'>The market in this link is unavailable for investment scenarios.</Alert>;
    }

    return (
        <Box component='section' aria-labelledby='investment-scenario-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography id='investment-scenario-title' variant='h6' component='h2'>Investment what-if</Typography>
            <Typography variant='body2' color='text.secondary'>Manual scenario, not a prediction. Inputs and results are not saved.</Typography>
            <ScenarioEntry price={price} />
        </Box>
    );
};
