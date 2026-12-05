// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Box, Button, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { panelPadding } from '../../../Design/responsive';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RaidAttendanceForCharacter, type RaidAttendance } from './Attendance';
import { attendanceText } from './attendanceText';

type RaidObservation = RaidAttendance['weeks'][number]['raids'][number];

const Raid = ({ raid }: { raid: RaidObservation }) => {
    const text = useTranslation(attendanceText);
    const format = useMessageFormat();
    const name = raid.name ?? (raid.instanceId != null ? format.fill(text.raidId, { id: raid.instanceId }) : text.unknownRaid);
    const difficulty = raid.difficulty ?? (raid.difficultyId != null ? format.fill(text.difficultyId, { id: raid.difficultyId }) : null);
    return <Box component='li' sx={{ overflowWrap: 'anywhere' }}>
        <Typography variant='body2'>{difficulty ? `${name} · ${difficulty}` : name}</Typography>
        {raid.enteredAt && <Typography variant='caption' component='div'>{format.fill(text.entered, { time: format.instant(raid.enteredAt) })}</Typography>}
        {raid.lockoutSeenAt && <Typography variant='caption' component='div'>{format.fill(text.lockout, { time: format.instant(raid.lockoutSeenAt) })}</Typography>}
    </Box>;
};

const AttendanceWeeks = ({ attendance, heading }: { attendance: RaidAttendance; heading: string }) => {
    const text = useTranslation(attendanceText);
    const format = useMessageFormat();
    return <>
        <Typography variant='body2' color='text.secondary'>{text.schedule}</Typography>
        {attendance.notObservedWeeks != null && <Typography role='status'>
            {format.fill(text.gaps, { count: attendance.notObservedWeeks })}
        </Typography>}
        <TableContainer role='region' aria-labelledby={heading} tabIndex={0}>
            <CardTable size='small' aria-labelledby={heading}>
                <TableHead><TableRow><TableCell>{text.week}</TableCell><TableCell>{text.observations}</TableCell></TableRow></TableHead>
                <TableBody>{attendance.weeks.map(week => <TableRow key={new Date(week.startsAt).toISOString()}>
                    <TableCell component='th' scope='row' sx={{ verticalAlign: 'top' }}>
                        {format.fill(text.range, { start: format.instant(week.startsAt), end: format.instant(week.endsAt) })}
                    </TableCell>
                    <TableCell>
                        {week.capturedAt ? <>
                            <Typography variant='caption' component='div' color='text.secondary'>{format.fill(text.lastCapture, { time: format.instant(week.capturedAt) })}</Typography>
                            {week.raids.length > 0 ? <Box component='ul' sx={{ my: 0.5, pl: 2.5 }}>
                                {week.raids.map(raid => <Raid key={JSON.stringify([raid.name, raid.instanceId, raid.difficultyId, raid.difficulty])} raid={raid} />)}
                            </Box> : text.noRaidSeen}
                        </> : text.notObserved}
                    </TableCell>
                </TableRow>)}</TableBody>
            </CardTable>
        </TableContainer>
    </>;
};

export const RaidAttendancePanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(attendanceText);
    const heading = useId();
    const [period, setPeriod] = useState(0);
    const [query] = RaidAttendanceForCharacter.use({ workspaceId, characterId, period });
    const attendance = query.hasData && query.data.period === period ? query.data : undefined;
    return <Paper component='section' variant='outlined' aria-labelledby={heading} sx={{ p: panelPadding, minWidth: 0, display: 'grid', gap: 1 }}>
        <Typography component='h2' variant='h2' id={heading}>{text.title}</Typography>
        <Typography color='text.secondary'>{text.note}</Typography>
        <QueryState {...query} hasData={!!attendance}>
            {attendance && (!attendance.isAvailable ? <Typography>{text.unavailable}</Typography>
                : !attendance.scheduleVersion ? <Typography>{text.noSchedule}</Typography>
                    : <AttendanceWeeks attendance={attendance} heading={heading} />)}
        </QueryState>
        {attendance?.scheduleVersion && <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
            <Button size='small' disabled={period === 0} onClick={() => setPeriod(period - 1)}>{text.newer}</Button>
            <Button size='small' disabled={!attendance.hasEarlier} onClick={() => setPeriod(period + 1)}>{text.older}</Button>
        </Box>}
    </Paper>;
};
