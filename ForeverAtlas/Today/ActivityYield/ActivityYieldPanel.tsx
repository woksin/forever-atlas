// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { MenuItem, TableBody, TableCell, TableContainer, TableHead, TableRow, TextField, Typography } from '@mui/material';
import { CardTable } from '../../Design/CardTable';
import { Panel } from '../../Design/Planning';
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
        <Typography variant='body2' color='text.secondary'>
            {format.fill(text.basis, { minimum: data.minimumSamples, when: format.instant(data.asOf) })}
        </Typography>
        <BuildMarkerNotes markers={markers} from={from} through={through} />
        <TableContainer>
            <CardTable size='small' aria-label={text.title}>
                <TableHead>
                    <TableRow>
                        <TableCell>{text.activity}</TableCell>
                        <TableCell align='right'>{text.finished}</TableCell>
                        <TableCell align='right'>{text.rated}</TableCell>
                        <TableCell>{text.rate}</TableCell>
                    </TableRow>
                </TableHead>
                <TableBody>
                    {data.activities.map(row => {
                        const { label, detail } = labels[row.activity];
                        return (
                            <TableRow key={row.activity}>
                                <TableCell component='th' scope='row'>
                                    {label}
                                    <Typography variant='caption' component='div' color='text.secondary'>{detail}</Typography>
                                </TableCell>
                                <TableCell align='right'>{row.finishedSessions == null ? text.notRecorded : format.number(row.finishedSessions)}</TableCell>
                                <TableCell align='right'>{format.number(row.ratedSessions)}</TableCell>
                                <TableCell>{observedRange(row)}</TableCell>
                            </TableRow>
                        );
                    })}
                </TableBody>
            </CardTable>
        </TableContainer>
        {data.farmPurseMovement && <Typography variant='body2' color='text.secondary'>
            {format.fill(text.purse, { count: data.farmPurseMovement.ratedSessions, range: observedRange(data.farmPurseMovement) })}
        </Typography>}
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
        <TextField select id='activity-yield-period' size='small' label={text.period} value={periodDays} onChange={event => setPeriodDays(Number(event.target.value))}>
            {periods.map(days => <MenuItem key={days} value={days}>{format.fill(text.lastDays, { days })}</MenuItem>)}
        </TextField>
    );

    return (
        <Panel title={text.title} aside={data?.isDemo ? undefined : chooser}>
            <QueryState isPerforming={result.isPerforming} hasData={data !== undefined} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={data?.activities.length === 0} emptyMessage={data?.isDemo ? text.demo : undefined}>
                {data && <YieldResults data={data} markers={markers} />}
            </QueryState>
        </Panel>
    );
};
