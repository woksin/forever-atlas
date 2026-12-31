// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Column, DataTableCore } from '@cratis/components/DataTables';
import type { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { FoldedSection } from '../../../Design/FoldedSection';
import { useMarketFormat } from '../../useMarketFormat';
import { SaleMailTimingInWorkspace, type SaleMailTimingBucket } from './SaleMailTiming';
import { saleMailTimingText } from './saleMailTimingText';

export const SaleMailTimingPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(saleMailTimingText);
    const { format } = useMarketFormat();
    const [timeZoneId] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC');
    const [result] = SaleMailTimingInWorkspace.use({ workspaceId, timeZoneId });
    const data = result.data;
    const weekdays = new Intl.DateTimeFormat(format.locale, { weekday: 'long', timeZone: 'UTC' });
    const hours = new Intl.DateTimeFormat(format.locale, { hour: 'numeric', minute: '2-digit', timeZone: 'UTC' });
    const dimensions = data?.weekdays?.length ? [
        { title: text.weekday, rows: data.weekdays, label: (slot: number) => weekdays.format(Date.UTC(2023, 0, 1 + slot)) },
        { title: text.hour, rows: data.hours, label: (slot: number) => hours.format(Date.UTC(2023, 0, 1, slot)) },
    ] : [];

    // Counts are withheld from small buckets, so a table with none of them has nothing to show yet.
    const hasData = dimensions.some(dimension => dimension.rows.some(row => row.count != null));
    const [choice, onChoose] = useState<boolean>();
    const failed = !result.isAuthorized || (!result.isSuccess && !result.isPerforming);
    return <section className='sell-section' aria-labelledby='sale-mail-timing-title'><FoldedSection title={text.title} titleId='sale-mail-timing-title' level='h3'
        choice={choice} onChoose={onChoose} hasData={hasData} sign={failed ? 'problem' : undefined}>
        <p className='sell-caption'>{text.note}</p>
        <QueryState {...result} hasData={result.hasData} isEmpty={!dimensions.length} emptyMessage={text.empty}>
            <p className='sell-caption'>{data && format.fill(text.buckets, { zone: data.timeZoneId, minimum: data.minimumSampleCount })}</p>
            {dimensions.map(dimension => <DataTableCore key={dimension.title} data={dimension.rows} dataKey='slot'
                emptyMessage={text.empty} pt={{ table: { 'aria-label': dimension.title } }}>
                <Column<SaleMailTimingBucket> header={dimension.title} body={row => dimension.label(row.slot)} />
                <Column<SaleMailTimingBucket> header={text.count} body={row => row.count?.toLocaleString(format.locale) ?? text.tooFew} />
                <Column<SaleMailTimingBucket> header={text.netCopper} body={row => row.netCopper == null ? '—' : BigInt(row.netCopper).toLocaleString(format.locale)} />
            </DataTableCore>)}
        </QueryState>
    </FoldedSection></section>;
};
