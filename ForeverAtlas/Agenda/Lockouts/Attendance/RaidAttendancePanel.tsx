// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Surface } from '@cratis/components/Common';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { RaidAttendanceForCharacter, type RaidAttendance } from './Attendance';
import { attendanceText } from './attendanceText';
import '../../agenda.css';

type RaidObservation = RaidAttendance['weeks'][number]['raids'][number];

const Raid = ({ raid }: { raid: RaidObservation }) => {
    const text = useTranslation(attendanceText);
    const format = useMessageFormat();
    const name = raid.name ?? (raid.instanceId != null ? format.fill(text.raidId, { id: raid.instanceId }) : text.unknownRaid);
    const difficulty = raid.difficulty ?? (raid.difficultyId != null ? format.fill(text.difficultyId, { id: raid.difficultyId }) : null);
    return <li className='agenda-wrap'>
        <p className='agenda-text agenda-text--small'>{difficulty ? `${name} · ${difficulty}` : name}</p>
        {raid.enteredAt && <div className='agenda-caption'>{format.fill(text.entered, { time: format.instant(raid.enteredAt) })}</div>}
        {raid.lockoutSeenAt && <div className='agenda-caption'>{format.fill(text.lockout, { time: format.instant(raid.lockoutSeenAt) })}</div>}
    </li>;
};

const AttendanceWeeks = ({ attendance, heading }: { attendance: RaidAttendance; heading: string }) => {
    const text = useTranslation(attendanceText);
    const format = useMessageFormat();
    return <>
        <p className='agenda-text agenda-text--small agenda-secondary'>{text.schedule}</p>
        {attendance.notObservedWeeks != null && <p role='status' className='agenda-text'>
            {format.fill(text.gaps, { count: attendance.notObservedWeeks })}
        </p>}
        <NativeCardTable aria-labelledby={heading}>
            <thead><tr><th scope='col'>{text.week}</th><th scope='col'>{text.observations}</th></tr></thead>
            <tbody>{attendance.weeks.map(week => <tr key={new Date(week.startsAt).toISOString()}>
                <th scope='row'>
                    {format.fill(text.range, { start: format.instant(week.startsAt), end: format.instant(week.endsAt) })}
                </th>
                <td>
                    {week.capturedAt ? <>
                        <div className='agenda-caption agenda-secondary'>{format.fill(text.lastCapture, { time: format.instant(week.capturedAt) })}</div>
                        {week.raids.length > 0 ? <ul className='agenda-list'>
                            {week.raids.map(raid => <Raid key={JSON.stringify([raid.name, raid.instanceId, raid.difficultyId, raid.difficulty])} raid={raid} />)}
                        </ul> : text.noRaidSeen}
                    </> : text.notObserved}
                </td>
            </tr>)}</tbody>
        </NativeCardTable>
    </>;
};

export const RaidAttendancePanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId: Guid }) => {
    const text = useTranslation(attendanceText);
    const heading = useId();
    const [period, setPeriod] = useState(0);
    const [query] = RaidAttendanceForCharacter.use({ workspaceId, characterId, period });
    const attendance = query.hasData && query.data.period === period ? query.data : undefined;
    return <Surface as='section' aria-labelledby={heading} className='agenda-panel'>
        <h2 id={heading} className='agenda-heading'>{text.title}</h2>
        <p className='agenda-text agenda-secondary'>{text.note}</p>
        <QueryState {...query} hasData={!!attendance}>
            {attendance && (!attendance.isAvailable ? <p className='agenda-text'>{text.unavailable}</p>
                : !attendance.scheduleVersion ? <p className='agenda-text'>{text.noSchedule}</p>
                    : <AttendanceWeeks attendance={attendance} heading={heading} />)}
        </QueryState>
        {attendance?.scheduleVersion && <div className='agenda-inline'>
            <Button size='small' variant='ghost' disabled={period === 0} onClick={() => setPeriod(period - 1)}>{text.newer}</Button>
            <Button size='small' variant='ghost' disabled={!attendance.hasEarlier} onClick={() => setPeriod(period + 1)}>{text.older}</Button>
        </div>}
    </Surface>;
};
