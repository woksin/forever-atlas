// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message } from '@cratis/components/Display';
import { Freshness } from '../../Freshness';
import { FixtureChip, FreshnessChip } from '../../MarketChips';
import { ItemPrice } from '../../Prices/Current/Current';
import { useEvidenceAgeLimits } from '../../../Design/EvidenceAgeContext';
import { freshnessOf } from '../../marketFormat';
import { useMarketFormat } from '../../useMarketFormat';
import { investmentText } from '../investmentText';
import { ScenarioCalculator } from './ScenarioCalculator';
import { isCopperAmount } from './simulateInvestment';
import './investment.css';

const ScenarioEntry = ({ price }: { price: ItemPrice }) => {
    const { panel: text } = useTranslation(investmentText);
    const { format, price: formatPrice, dateTime: formatDateTime } = useMarketFormat();
    const freshness = freshnessOf(price.observedAt, undefined, useEvidenceAgeLimits());
    const hasProvenance = !!price.providerId?.trim() && freshness !== Freshness.Unknown;

    return (
        <>
            {hasProvenance && (
                <div className='investment-row'>
                    <p className='investment-text investment-muted'>
                        {format.fill(text.provenance, { market: price.marketKey, provider: price.providerId ?? '', factType: price.factType ?? '' })}{' '}
                        <time dateTime={new Date(price.observedAt).toISOString()}>{formatDateTime(price.observedAt)}</time>
                    </p>
                    <FreshnessChip observedAt={price.observedAt} factType={price.factType} />
                    {price.isFixture && <FixtureChip />}
                </div>
            )}
            {hasProvenance && isCopperAmount(price.askCopper, 1) ? (
                <>
                    <p className='investment-text'>{format.fill(text.entry, { price: formatPrice(price.askCopper) })}</p>
                    {freshness === Freshness.Stale && <div role='alert'><Message severity='warn' text={text.stale} live={false} /></div>}
                    <ScenarioCalculator entryCopper={price.askCopper} />
                </>
            ) : <div role='alert'><Message severity='info' text={text.noAsk} live={false} /></div>}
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
        return <div role='alert'><Message severity='warn' text={text.unavailableMarket} live={false} /></div>;
    }

    return (
        <section aria-labelledby='investment-scenario-title' className='investment-section'>
            <h2 id='investment-scenario-title' className='investment-heading'>{text.title}</h2>
            <p className='investment-text investment-muted'>{text.note}</p>
            <ScenarioEntry price={price} />
        </section>
    );
};
