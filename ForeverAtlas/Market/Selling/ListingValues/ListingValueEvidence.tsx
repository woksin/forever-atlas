// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { PriceHistoryLabel, type HistoryDepth } from '../../../Economy/Pricing/PriceHistoryLabel';
import { useTranslation } from '@cratis/arc.react';
import { formatSignedCopper } from '../../../Design/Planning';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { listingValueText } from './listingValueText';
import './ListingValueEvidence.css';

type Value = { expectedCopper?: number | null; sampleSize: number; source: string; hasDeposit: boolean; proposedUnitCopper: number; historyDepth?: HistoryDepth | null };

export const ListingValueEvidence = ({ value, showPrice }: { value?: Value | null; showPrice?: boolean }) => {
    const text = useTranslation(listingValueText);
    const format = useMessageFormat();
    if (!value) return <span>—</span>;

    const sources: Record<string, string> = { item: text.item, below: text.below, near: text.near, above: text.above };
    const amount = value.expectedCopper;
    return <>
        {amount == null ? text.insufficient : format.fill(text.estimated, {
            amount: formatSignedCopper(Math.sign(amount) * Math.round(Math.abs(amount)), format.locale),
        })}
        <span className='listing-value__caption'>
            {format.fill(text.evidence, { source: sources[value.source] ?? value.source, count: value.sampleSize })}
            {amount != null && ` · ${text.feeAssumption}`}
            {amount != null && !value.hasDeposit ? ` · ${text.depositUnknown}` : ''}
        </span>
        <PriceHistoryLabel depth={value.historyDepth} />
        {showPrice && <span className='listing-value__caption'>
            {format.fill(text.unitPrice, { amount: formatSignedCopper(value.proposedUnitCopper, format.locale) })}
        </span>}
    </>;
};

export interface ListingValueHeadingCellProps {
    /** Whether the column is currently sorted by listing value (descending). */
    sorted: boolean;
    /** Toggles the descending listing-value sort. */
    onToggle: () => void;
}

/**
 * Column heading for native tables: a `th scope='col'` with `aria-sort` and a real
 * `button type='button'` sort control; descending only.
 */
export const ListingValueHeadingCell = ({ sorted, onToggle }: ListingValueHeadingCellProps) => {
    const text = useTranslation(listingValueText);
    return <th scope='col' aria-sort={sorted ? 'descending' : undefined} className='listing-value__heading'>
        <button type='button' className='listing-value__sort' data-sorted={sorted ? 'true' : undefined}
            onClick={onToggle} aria-label={sorted ? text.resetSort : text.sort}>
            {text.title}
            <span aria-hidden='true' className='listing-value__sort-icon'>↓</span>
        </button>
    </th>;
};

/** Explicit opt-in only; missing estimates go last and ties retain the original order. */
export const byListingValue = <T extends { sellThroughValue?: Value | null }>(rows: T[], sorted: boolean): T[] => {
    const valueOf = (row: T) => row.sellThroughValue?.expectedCopper ?? -Infinity;
    return sorted ? [...rows].sort((a, b) => valueOf(b) - valueOf(a) || 0) : rows;
};
