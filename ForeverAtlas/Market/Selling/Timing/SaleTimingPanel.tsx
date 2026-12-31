// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState, type CSSProperties } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { ChartAlternative } from '../../../Design/ChartAlternative';
import { QueryState } from '../../../Design/QueryState';
import { FoldedSection } from '../../../Design/FoldedSection';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { SaleTimingInWorkspace, type SaleTiming } from './SaleTiming';
import { saleTimingText } from './saleTimingText';
import './SaleTimingPanel.css';

const days = Array.from({ length: 7 }, (_, day) => day);
const hours = Array.from({ length: 24 }, (_, hour) => hour);
const hourLabel = (hour: number) => String(hour).padStart(2, '0');
const range = (first: string, last: string) => first === last ? first : `${first}–${last}`;

const hasMail = (timing: SaleTiming) => timing.buckets.some(bucket => bucket.sales > 0 || bucket.expiries > 0);

const SaleTimingChart = ({ timing }: { timing: SaleTiming }) => {
    const text = useTranslation(saleTimingText);
    const format = useMessageFormat();
    const weekday = new Intl.DateTimeFormat(format.locale, { weekday: 'short', timeZone: 'UTC' });
    const count = new Intl.NumberFormat(format.locale);
    const dayLabel = (day: number) => weekday.format(Date.UTC(2026, 0, 5 + day));
    const { buckets, cluster } = timing;
    if (!hasMail(timing)) return <p className='sell-caption'>{format.fill(text.noMail, { days: timing.windowDays })}</p>;
    const summary = !timing.enoughSales ? text.notEnoughSales : cluster ? format.fill(text.cluster, {
        days: range(dayLabel(cluster.firstDay), dayLabel(cluster.lastDay)),
        hours: range(hourLabel(cluster.firstHour), hourLabel(cluster.lastHour)),
    }) : text.noCluster;
    const peakSales = Math.max(1, ...buckets.map(bucket => bucket.sales));
    const peakExpiries = Math.max(1, ...buckets.map(bucket => bucket.expiries));
    const cellStyle = (count: number, peak: number) => ({ '--timing-intensity': `${30 * count / peak}%` }) as CSSProperties;
    const rows = buckets.map(bucket => [dayLabel(bucket.day), `${hourLabel(bucket.hour)}:00`,
        count.format(bucket.sales), count.format(bucket.expiries)]);

    return <ChartAlternative label={text.title} summary={summary} columns={[text.day, text.hour, text.sales, text.expiries]} rows={rows}
        note={format.fill(text.window, { days: timing.windowDays, zone: timing.timeZoneId })}>
        <p className='sell-caption'>{text.legend}</p>
        <div className='sale-timing-scroll' tabIndex={0} role='region' aria-label={text.grid}>
            <div className='sale-timing-grid' aria-hidden='true'>
                <span />
                {hours.map(hour => <span key={hour}>{hourLabel(hour)}</span>)}
                {days.map(day => <div className='sale-timing-row' key={day}>
                    <span>{dayLabel(day)}</span>
                    {buckets.slice(day * hours.length, (day + 1) * hours.length).map(bucket => <span className='sale-timing-cell' key={bucket.hour}>
                        <span className='sale-timing-sales' style={cellStyle(bucket.sales, peakSales)}>{count.format(bucket.sales)}</span>
                        <span className='sale-timing-expiries' style={cellStyle(bucket.expiries, peakExpiries)}>{count.format(bucket.expiries)}</span>
                    </span>)}
                </div>)}
            </div>
        </div>
    </ChartAlternative>;
};

export const SaleTimingPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(saleTimingText);
    const titleId = useId();
    const [timeZoneId] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC');
    const [result] = SaleTimingInWorkspace.use({ workspaceId, timeZoneId });
    const [choice, onChoose] = useState<boolean>();
    const failed = !result.isAuthorized || (!result.isSuccess && !result.isPerforming);
    return <section className='sell-section' aria-labelledby={titleId}><FoldedSection title={text.title} titleId={titleId} level='h3'
        choice={choice} onChoose={onChoose} hasData={!!result.data?.buckets && hasMail(result.data)} sign={failed ? 'problem' : undefined}>
        <p className='sell-caption'>{text.note}</p>
        <QueryState {...result} hasData={result.hasData}>
            {result.data?.buckets && <SaleTimingChart timing={result.data} />}
        </QueryState>
    </FoldedSection></section>;
};
