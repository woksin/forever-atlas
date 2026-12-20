// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { BuyTimingForItem, type BuyTimingCell } from './BuyTiming';
import { buyTimingText } from './buyTimingText';
import './BuyTimingPanel.css';

const days = Array.from({ length: 7 }, (_, day) => day);
const hours = Array.from({ length: 24 }, (_, hour) => hour);

const BuyTimingGrid = ({ cells }: { cells: BuyTimingCell[] }) => {
    const text = useTranslation(buyTimingText);
    const { locale } = useMessageFormat();
    const legendId = useId();
    const weekday = new Intl.DateTimeFormat(locale, { weekday: 'short', timeZone: 'UTC' });
    const number = new Intl.NumberFormat(locale, { maximumSignificantDigits: 3 });
    const median = number.format(1);
    const cellContent = ({ hour, priceIndex }: BuyTimingCell) => {
        if (priceIndex == null) return <td key={hour}>{text.tooFewScans}</td>;
        const index = number.format(priceIndex);
        const tone = index === median ? 'median' : priceIndex < 1 ? 'lower' : 'higher';
        return <td key={hour} data-price-tone={tone}>{index}×</td>;
    };

    return <>
        <p id={legendId} className='atlas-text-secondary'>{text.legend}</p>
        <div className='buy-timing-scroll' tabIndex={0} role='region' aria-label={text.grid}>
            <table className='buy-timing-grid' aria-label={text.grid} aria-describedby={legendId}>
                <thead><tr>
                    <th scope='col'>{text.day}</th>
                    {hours.map(hour => <th key={hour} scope='col'>{String(hour).padStart(2, '0')}:00</th>)}
                </tr></thead>
                <tbody>{days.map(day => <tr key={day}>
                    <th scope='row'>{weekday.format(Date.UTC(2026, 0, 5 + day))}</th>
                    {cells.filter(cell => cell.day === day).map(cellContent)}
                </tr>)}</tbody>
            </table>
        </div>
    </>;
};

export const BuyTimingPanel = ({ marketKey, itemId, isFixture }: { marketKey: string; itemId: number; isFixture: boolean }) => {
    const titleId = useId();
    const text = useTranslation(buyTimingText);
    const format = useMessageFormat();
    const timeZoneId = Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC';
    const [result] = BuyTimingForItem.use({ marketKey, itemId, isFixture, timeZoneId });
    const timing = result.data;
    const cells = timing?.cells ?? [];

    return <section aria-labelledby={titleId}>
        <h2 id={titleId} className='market-item-page__section-title'>{text.title}</h2>
        <p className='buy-timing-note'>{text.note}</p>
        <QueryState isPerforming={result.isPerforming} isReady={result.isReady} hasData={result.hasData}
            isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={cells.length === 0} emptyMessage={text.noHistory}>
            <p className='atlas-text-secondary'>{format.fill(text.window, { zone: timing?.timeZoneId ?? timeZoneId })}</p>
            <BuyTimingGrid cells={cells} />
        </QueryState>
    </section>;
};
