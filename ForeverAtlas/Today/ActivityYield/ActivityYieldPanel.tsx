// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { LabeledDropdown } from '../../Design/LabeledDropdown';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { FoldedPanel } from '../../Design/Planning';
import { QueryState } from '../../Design/QueryState';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { ActivityYieldForWorkspace } from './ActivityYield';
import type { ActivityYieldComparison, ActivityYieldRow } from './ActivityYield';
import { activityYieldText } from './activityYieldText';
import { YieldActivity } from './YieldActivity';
import { formatRange } from '../../Design/evidence';
import type { BuildMarker } from '../../Accounts/Import/BuildMarkers/BuildMarkers';
import { BuildMarkerNotes } from '../../Accounts/Import/BuildMarkers/BuildMarkerNotes';
import { useBuildMarkers } from '../../Accounts/Import/BuildMarkers/useBuildMarkers';
import './ActivityYieldPanel.css';

const periods = [7, 30, 90];

const YieldResults = ({ data, markers }: { data: ActivityYieldComparison; markers: readonly BuildMarker[] }) => {
    const text = useTranslation(activityYieldText);
    const format = useMessageFormat();
    const labels = {
        [YieldActivity.farming]: text.farming,
        [YieldActivity.cooldownCrafts]: text.cooldownCrafts,
        [YieldActivity.auctionTrading]: text.auctionTrading,
        [YieldActivity.raidCash]: text.raidCash,
    };
    const gold = new Intl.NumberFormat(format.locale, { maximumFractionDigits: 2 });

    const observedRange = ({ lowCopperPerHour: low, highCopperPerHour: high }: Pick<ActivityYieldRow, 'lowCopperPerHour' | 'highCopperPerHour'>) =>
        low == null || high == null ? text.insufficient : format.fill(text.range, { range: formatRange(gold.format(low / 10000), gold.format(high / 10000), format.locale) });

    const through = new Date(data.asOf).getTime();
    const from = through - data.periodDays * 86_400_000;
    return <>
        <p className='activity-yield__note'>
            {format.fill(text.basis, { minimum: data.minimumSamples, when: format.instant(data.asOf) })}
        </p>
        <BuildMarkerNotes markers={markers} from={from} through={through} />
        <NativeCardTable aria-label={text.title}>
            <thead>
                <tr>
                    <th scope='col'>{text.activity}</th>
                    <th scope='col' className='activity-yield__end'>{text.finished}</th>
                    <th scope='col' className='activity-yield__end'>{text.rated}</th>
                    <th scope='col'>{text.rate}</th>
                </tr>
            </thead>
            <tbody>
                {data.activities.map(row => {
                    const { label, detail } = labels[row.activity];
                    return (
                        <tr key={row.activity}>
                            <th scope='row'>
                                {label}
                                <span className='activity-yield__detail'>{detail}</span>
                            </th>
                            <td className='activity-yield__end'>{row.finishedSessions == null ? text.notRecorded : format.number(row.finishedSessions)}</td>
                            <td className='activity-yield__end'>{format.number(row.ratedSessions)}</td>
                            <td>{observedRange(row)}</td>
                        </tr>
                    );
                })}
            </tbody>
        </NativeCardTable>
        {data.farmPurseMovement && <p className='activity-yield__note'>
            {format.fill(text.purse, { count: data.farmPurseMovement.ratedSessions, range: observedRange(data.farmPurseMovement) })}
        </p>}
    </>;
};

export const ActivityYieldPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(activityYieldText);
    const format = useMessageFormat();
    const [periodDays, setPeriodDays] = useState(30);
    const [result] = ActivityYieldForWorkspace.use({ workspaceId, periodDays });
    const data = result.hasData && result.data?.periodDays === periodDays ? result.data : undefined;
    const markers = useBuildMarkers(data && !data.isDemo ? workspaceId : undefined);
    const chooser = (
        <LabeledDropdown label={text.period} value={periodDays} onChange={setPeriodDays}
            options={periods.map(days => ({ value: days, label: format.fill(text.lastDays, { days }) }))} />
    );

    return (
        <FoldedPanel title={text.title}>
            {!data?.isDemo && chooser}
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={data !== undefined} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={data?.activities.length === 0} emptyMessage={data?.isDemo ? text.demo : undefined}>
                {data && <YieldResults data={data} markers={markers} />}
            </QueryState>
        </FoldedPanel>
    );
};
