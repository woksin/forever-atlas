// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Box, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Freshness } from '../../Freshness';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import { ItemPrice } from '../../Prices/Current/Current';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { freshnessOf } from '../../marketFormat';
import { useMarketFormat } from '../../useMarketFormat';
import { investmentText } from '../investmentText';
import { ScenarioCalculator } from './ScenarioCalculator';
import { isCopperAmount } from './simulateInvestment';

const ScenarioEntry = ({ price }: { price: ItemPrice }) => {
    const { panel: text } = useTranslation(investmentText);
    const { format, price: formatPrice, dateTime: formatDateTime } = useMarketFormat();
    const freshness = freshnessOf(price.observedAt, undefined, useEvidenceAgeLimits());
    const hasProvenance = !!price.providerId?.trim() && freshness !== Freshness.Unknown;

    return (
        <>
            {hasProvenance && (
                <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1 }}>
                    <Typography variant='body2' color='text.secondary'>
                        {format.fill(text.provenance, { market: price.marketKey, provider: price.providerId ?? '', factType: price.factType ?? '' })}{' '}
                        <time dateTime={new Date(price.observedAt).toISOString()}>{formatDateTime(price.observedAt)}</time>
                    </Typography>
                    <FreshnessChip observedAt={price.observedAt} factType={price.factType} />
                    {price.isFixture && <FixtureChip />}
                </Box>
            )}
            {hasProvenance && isCopperAmount(price.askCopper, 1) ? (
                <>
                    <Typography variant='body2'>{format.fill(text.entry, { price: formatPrice(price.askCopper) })}</Typography>
                    {freshness === Freshness.Stale && <Alert severity='warning'>{text.stale}</Alert>}
                    <ScenarioCalculator entryCopper={price.askCopper} />
                </>
            ) : <Alert severity='info'>{text.noAsk}</Alert>}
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
    const { panel: text } = useTranslation(investmentText);
    if (isMarketSelectionFailed) return null;
    if (requestedMarket !== null && requestedMarket !== price.marketKey) {
        return <Alert severity='warning'>{text.unavailableMarket}</Alert>;
    }

    return (
        <Box component='section' aria-labelledby='investment-scenario-title' sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
            <Typography id='investment-scenario-title' variant='h6' component='h2'>{text.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
            <ScenarioEntry price={price} />
        </Box>
    );
};
