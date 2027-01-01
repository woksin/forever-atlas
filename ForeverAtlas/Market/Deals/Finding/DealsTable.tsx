// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import type { ReactNode } from 'react';
import { Tag } from '@cratis/components/Display';
import { Link } from 'react-router-dom';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { formatCopper, formatRelative } from '../../../Design/format';
import { PriceHistoryLabel } from '../../../Economy/Pricing/PriceHistoryLabel';
import { StockDetails, StockFree, StockWarnings } from '../../../Inventory/Stock/Claims/StockEvidence';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { sellStockSign } from '../../Selling/Advisor/sellStockSign';
import { sellText } from '../../Selling/sellText';
import { dealLabel, dealText } from '../dealText';
import { MarketDeal } from './Finding';
import '../deals.css';

/** A scan is evidence at a point in time, never a current or confirmed listing. */
const ScanTime = ({ observedAt, factType }: { observedAt?: Date | string | null; factType: string }) => {
    const { table } = useTranslation(dealText);
    const format = useMessageFormat();
    if (!observedAt) return <>{table.unknownTime}</>;
    const time = format.instant(observedAt);
    return <>{factType === 'inferred'
        ? format.fill(table.observedNoLaterThan, { time })
        : format.fill(table.observed, { time, age: formatRelative(observedAt, new Date(), format.locale) })}</>;
};

const Evidence = ({ deal }: { deal: MarketDeal }) => {
    const { table, confidence } = useTranslation(dealText);
    const format = useMessageFormat();
    const evidence = deal.evidence;
    return <div className='deals-section deals-section--tight'>
        <p className='deals-text'><ScanTime observedAt={evidence.observedAt} factType={evidence.factType} /></p>
        <div className='deals-row'>
            <Tag severity='secondary' value={format.fill(table.source, { source: evidence.source })} />
            <PriceHistoryLabel depth={evidence.historyDepth} />
            {deal.kind !== 'below-vendor' && <Tag severity='secondary'
                value={format.fill(table.confidence, { level: dealLabel(confidence, evidence.confidence) })} />}
        </div>
    </div>;
};

const Reagents = ({ craft }: { craft: NonNullable<MarketDeal['craft']> }) => {
    const { table } = useTranslation(dealText);
    const format = useMessageFormat();
    return <div>
        <p className='deals-text'>
            {format.fill(table.craftOutput, {
                recipe: craft.recipeName, profession: craft.professionKey, count: craft.outputQuantity,
                price: formatCopper(craft.typicalUnitCopper, format.locale),
            })}
            {craft.knownBy.length > 0 && <> {format.fill(table.knownBy, { characters: craft.knownBy.join(', ') })}</>}
        </p>
        <NativeCardTable aria-label={format.fill(table.reagents, { recipe: craft.recipeName })} layout='brief' className='deals-reagents'>
            <thead>
                <tr>
                    <th scope='col'>{table.reagent}</th><th scope='col' className='deals-align-end'>{table.quantity}</th>
                    <th scope='col' className='deals-align-end'>{table.reagentAsk}</th><th scope='col'>{table.reagentScan}</th>
                </tr>
            </thead>
            <tbody>
                {craft.reagents.map(reagent => (
                    <tr key={reagent.itemId}>
                        <th scope='row'>{reagent.itemName}</th>
                        <td className='deals-align-end'>{format.number(reagent.quantity)}</td>
                        <td className='deals-align-end'>{formatCopper(reagent.unitCopper, format.locale)}</td>
                        <td>
                            <ScanTime observedAt={reagent.observedAt} factType={reagent.factType} />
                            {' · '}{format.fill(table.source, { source: reagent.source })}
                            {reagent.isStale && <> · {table.stale}</>}{reagent.isFixture && <> · {table.fixture}</>}
                        </td>
                    </tr>
                ))}
            </tbody>
        </NativeCardTable>
    </div>;
};

const Details = ({ workspaceId, deal }: { workspaceId: Guid; deal: MarketDeal }) => {
    const { table, assumptions, comparisons } = useTranslation(dealText);
    const format = useMessageFormat();
    const assumptionText = (assumption: MarketDeal['assumptions'][number]) => {
        const template = dealLabel(assumptions, assumption.code);
        if (template === assumption.code) return assumption.text;
        switch (assumption.code) {
            case 'cut-applied':
                return assumption.amount == null ? assumption.text
                    : format.fill(template, { percent: format.number(assumption.amount), source: assumption.source ?? '' });
            case 'deposit-deducted':
                return assumption.amount == null ? assumption.text
                    : format.fill(template, { deposit: formatCopper(assumption.amount, format.locale) });
            default:
                return template;
        }
    };
    return <div className='deals-section deals-section--tight deals-table-details'>
        <Evidence deal={deal} />
        <p className='deals-text'>{table.comparison}: {deal.craft && deal.assumptions.some(assumption => assumption.code === 'deposit-unknown')
            ? assumptions['deposit-unknown'] : dealLabel(comparisons, deal.kind)}</p>
        {deal.stock && <>
            <StockWarnings position={deal.stock} />
            <StockDetails workspaceId={workspaceId} itemId={deal.itemId} itemName={deal.itemName} />
        </>}
        {deal.kind === 'below-vendor' && (
            <p className='deals-text'>{deal.vendorObservedAt
                ? format.fill(table.vendorObserved, { time: format.instant(deal.vendorObservedAt) }) : table.vendorTimeUnknown}</p>
        )}
        {deal.kind === 'below-typical' && deal.percentOfTypical != null && (
            <p className='deals-text'>{format.fill(table.typical, {
                percent: format.number(deal.percentOfTypical, 1), price: formatCopper(deal.compareCopper, format.locale),
            })}</p>
        )}
        {deal.evidence.unitsListed != null && (
            <p className='deals-text'>{format.fill(table.units, { count: deal.evidence.unitsListed })}</p>
        )}
        {deal.craft && <Reagents craft={deal.craft} />}
        <div>
            <p className='deals-text deals-strong'>{table.assumptions}</p>
            <ul className='deals-bullets'>
                {deal.assumptions.map(assumption => <li key={assumption.code}>{assumptionText(assumption)}</li>)}
            </ul>
        </div>
    </div>;
};

export interface DealsTableProps {
    workspaceId: Guid;
    deals: MarketDeal[];
    renderActions?: (deal: MarketDeal) => ReactNode;
}

/** One row per observed price gap, with the scan it rests on beside it and the assumptions one click away. */
export const DealsTable = ({ workspaceId, deals, renderActions }: DealsTableProps) => {
    const { table, kinds, assumptions } = useTranslation(dealText);
    const { results: sell } = useTranslation(sellText);
    const format = useMessageFormat();
    return (
        <NativeCardTable aria-label={table.name} layout='brief'>
            <thead>
                <tr>
                    <th scope='col'>{table.item}</th>
                    <th scope='col'>{table.kind}</th>
                    <th scope='col' className='deals-align-end'>{table.cost}</th>
                    <th scope='col' className='deals-align-end'>{table.comparison}</th>
                    <th scope='col' className='deals-align-end'>{table.gap}</th>
                    <th scope='col'>{table.evidence}</th>
                    <th scope='col' />
                </tr>
            </thead>
            <tbody>
                {deals.map(deal => {
                    const key = `${deal.kind}:${deal.itemId}:${deal.craft?.recipeId ?? ''}`;
                    const sign = sellStockSign(deal.stock);
                    const noDeposit = deal.craft && deal.assumptions.some(assumption => assumption.code === 'deposit-unknown');
                    return (
                        <tr key={key}>
                            <th scope='row'>
                                <div className='deals-row'>
                                    <Link to={`/market/items/${deal.itemId}`}>{deal.itemName}</Link>
                                    {sign && <Tag severity='warn' value={sell[sign]} />}
                                    {deal.evidence.isStale && <Tag severity='danger' value={table.stale} />}
                                    {deal.evidence.isFixture && <Tag severity='warn' value={table.fixture} />}
                                </div>
                                {deal.craft && <p className='deals-text deals-muted'>{format.fill(table.craft, { recipe: deal.craft.recipeName })}</p>}
                                {deal.stock && <StockFree position={deal.stock} />}
                            </th>
                            <td>{dealLabel(kinds, deal.kind)}</td>
                            <td className='deals-align-end'>
                                {formatCopper(deal.costCopper, format.locale)}
                                <p className='deals-text deals-muted'>{deal.craft ? table.craftCost : table.askCost}</p>
                            </td>
                            <td className='deals-align-end'>
                                {formatCopper(deal.compareCopper, format.locale)}
                                {noDeposit && <Tag severity='warn' value={table.noDeposit} />}
                            </td>
                            <td className='deals-align-end'>
                                {formatCopper(deal.profitCopper, format.locale)}
                                <p className='deals-text deals-muted'>{deal.craft ? table.craftGap : table.unitGap}</p>
                                {deal.craft && <span className='deals-caption'>{assumptions['fee-scenario']}</span>}
                            </td>
                            <td className='deals-row-evidence'>
                                <details>
                                    <summary aria-label={format.fill(table.showDetailsFor, { item: deal.itemName })}>{table.evidence}</summary>
                                    <Details workspaceId={workspaceId} deal={deal} />
                                </details>
                            </td>
                            <td className='native-card-table__action'>
                                <div className='deals-row deals-row--end'>{renderActions?.(deal)}</div>
                            </td>
                        </tr>
                    );
                })}
            </tbody>
        </NativeCardTable>
    );
};
