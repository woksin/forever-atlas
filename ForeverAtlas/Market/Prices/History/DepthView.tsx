// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { NativeCardTable } from '../../../Design/NativeCardTable';
import { DepthStep } from './History';
import { FreshnessChip } from '../../MarketChips';
import { usePricesLabels } from '../usePricesLabels';
import '../PricesViews.css';

export interface DepthViewProps {
    depth?: DepthStep[];
    observedAt?: Date;
}

/** The ask book at its own observation time: what each further unit costs, cheapest first. */
export const DepthView = ({ depth, observedAt }: DepthViewProps) => {
    const { text, format, price: formatPrice, quantity: formatQuantity } = usePricesLabels();
    if (!depth) {
        return <p className='prices-text prices-muted'>{text.depth.unknown}</p>;
    }
    if (depth.length === 0) {
        return (
            <div className='prices-row'>
                <p className='prices-text prices-muted'>{text.depth.nothingListed}</p>
                <FreshnessChip observedAt={observedAt} />
            </div>
        );
    }
    const total = depth[depth.length - 1].cumulativeQuantity;

    return (
        <div className='prices-section'>
            <div className='prices-row'>
                <p className='prices-text prices-muted'>{format.fill(text.depth.book, { units: formatQuantity(total), levels: depth.length })}</p>
                <FreshnessChip observedAt={observedAt} />
            </div>
            <NativeCardTable layout='scroll' regionClassName='prices-table-region' aria-label={text.depth.tableLabel}>
                <thead>
                    <tr>
                        <th scope='col' className='prices-number'>{text.depth.unitPrice}</th>
                        <th scope='col' className='prices-number'>{text.depth.units}</th>
                        <th scope='col' className='prices-number'>{text.depth.listings}</th>
                        <th scope='col' className='prices-number'>{text.depth.cumulativeUnits}</th>
                        <th scope='col' className='prices-number'>{text.depth.costToBuy}</th>
                        <th scope='col' className='prices-number'>{text.depth.averageUnitCost}</th>
                        <th scope='col' className='prices-share-cell'>{text.depth.share}</th>
                    </tr>
                </thead>
                <tbody>
                    {depth.map(step => (
                        <tr key={step.unitPriceCopper}>
                            <th scope='row' className='prices-number'>{formatPrice(step.unitPriceCopper)}</th>
                            <td className='prices-number'>{formatQuantity(step.quantity)}</td>
                            <td className='prices-number'>{formatQuantity(step.listings)}</td>
                            <td className='prices-number'>{formatQuantity(step.cumulativeQuantity)}</td>
                            <td className='prices-number'>{formatPrice(step.cumulativeCostCopper)}</td>
                            <td className='prices-number'>{formatPrice(Math.ceil(step.cumulativeCostCopper / step.cumulativeQuantity))}</td>
                            <td>
                                <div className='prices-share-track' aria-hidden>
                                    <div className='prices-share-bar' style={{ width: `${Math.max(2, (step.cumulativeQuantity / total) * 100)}%` }} />
                                </div>
                            </td>
                        </tr>
                    ))}
                </tbody>
            </NativeCardTable>
            <span className='prices-muted-caption'>{text.depth.note}</span>
        </div>
    );
};
