// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { BuyTimingForItem, type BuyTimingCell } from './BuyTiming';
import { buyTimingText } from './buyTimingText';
import { cheapestTime } from './cheapestTime';
import './BuyTimingPanel.css';

const days = Array.from({ length: 7 }, (_, day) => day);

const BuyTimingGrid = ({ cells }: { cells: BuyTimingCell[] }) => {
    const text = useTranslation(buyTimingText);
    const format = useMessageFormat();
    const { locale } = format;
    const legendId = useId();
    const weekday = new Intl.DateTimeFormat(locale, { weekday: 'short', timeZone: 'UTC' });
    const longWeekday = new Intl.DateTimeFormat(locale, { weekday: 'long', timeZone: 'UTC' });
    const percent = new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 1, signDisplay: 'exceptZero' });
    const plainPercent = new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 1 });
    const dateOf = (day: number) => Date.UTC(2026, 0, 5 + day);
    const clock = (hour: number) => `${String(hour).padStart(2, '0')}:00`;
    const cheapest = cheapestTime(cells);
    const scanned = cells.filter(cell => cell.priceIndex != null).map(cell => cell.hour);
    if (scanned.length === 0) return <p>{text.tooFewScans}</p>;

    const [first, last] = [Math.min(...scanned), Math.max(...scanned)];
    const shown = cells.filter(cell => cell.hour >= first && cell.hour <= last);
    const hours = Array.from({ length: last - first + 1 }, (_, index) => first + index);
    const cellContent = ({ hour, priceIndex }: BuyTimingCell) => {
        if (priceIndex == null) return <td key={hour} aria-label={text.tooFewScans} title={text.tooFewScans} />;
        const difference = percent.format(priceIndex - 1);
        const tone = difference === percent.format(0) ? 'median' : priceIndex < 1 ? 'lower' : 'higher';
        return <td key={hour} data-price-tone={tone}>{difference}</td>;
    };

    return <>
        <p>{cheapest
            ? format.fill(text.cheapest, { day: longWeekday.format(dateOf(cheapest.day)), hour: clock(cheapest.hour), percent: plainPercent.format(1 - cheapest.priceIndex) })
            : text.noCheaperTime}</p>
        <p id={legendId} className='atlas-text-secondary'>{text.legend}</p>
        <div className='buy-timing-scroll' tabIndex={0} role='region' aria-label={text.grid}>
            <table className='buy-timing-grid' aria-label={text.grid} aria-describedby={legendId}>
                <thead><tr>
                    <th scope='col'>{text.day}</th>
                    {hours.map(hour => <th key={hour} scope='col'>{clock(hour)}</th>)}
                </tr></thead>
                <tbody>{days.map(day => <tr key={day}>
                    <th scope='row'>{weekday.format(dateOf(day))}</th>
                    {shown.filter(cell => cell.day === day).map(cellContent)}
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
