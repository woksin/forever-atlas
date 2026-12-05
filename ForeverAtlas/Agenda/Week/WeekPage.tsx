// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, Chip, Link, Paper, TextField, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { EquipmentInWorkspace } from '../../Characters/Roster/Detail/EquipmentQuery';
import { readEquipmentAuditPreferences } from '../../Characters/Equipment/Audit/equipmentPreferences';
import { RaidPlansInWorkspace } from '../../Progression/Raids/Plans/Plans';
import { useLinkedRaidPrep } from '../../Progression/RaidPrep/Summary/useLinkedRaidPrep';
import { GoldGoalsInWorkspace } from '../../Goals/Gold/Progress/Progress';
import { TimersInWorkspace } from '../Timers/Listing/Listing';
import { RemindersInWorkspace } from '../Reminders/Listing/Listing';
import { MailExpiriesInWorkspace } from '../Mailbox/Expiring/Expiring';
import { UpcomingResets } from '../Resets/Upcoming/Upcoming';
import { toAgendaItems, toGoldGoalAgendaItems } from '../agendaItems';
import { useNow } from '../useNow';
import { useCharacterNames } from '../../Farming/useCharacterNames';
import { useCharacterFilter } from '../../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../../Characters/Filter/CharacterFilterSelect';
import { QueryState } from '../../Design/QueryState';
import { buildWeek, isValidZone, WeekItem } from './weekItems';
import { downloadWeekCalendar } from './downloadWeekCalendar';

const browserZone = (): string => Intl.DateTimeFormat().resolvedOptions().timeZone;
const today = (): string => new Date().toLocaleDateString('en-CA');

const timeIn = (at: Date, timeZone: string): string =>
    new Intl.DateTimeFormat(undefined, { timeStyle: 'short', timeZoneName: 'short', timeZone }).format(at);
const dayTitle = (date: string): string =>
    new Intl.DateTimeFormat(undefined, { dateStyle: 'full', timeZone: 'UTC' }).format(new Date(`${date}T00:00:00Z`));

const WeekRow = ({ item, timeZone, showDate, prep }: { item: WeekItem; timeZone: string; showDate?: boolean; prep?: string }) => (
    <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', py: 0.5 }}>
        <Chip size='small' variant='outlined' color={item.statusTone} label={item.statusLabel} sx={{ minWidth: 110 }} />
        <Box sx={{ flexGrow: 1, minWidth: 220 }}>
            <Typography sx={item.cancelled ? { textDecoration: 'line-through' } : undefined}>{item.title}</Typography>
            <Typography variant='caption' color='text.secondary' component='div'>
                {item.sourceLabel} · {showDate ? new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short', timeZoneName: 'short', timeZone }).format(item.at) : timeIn(item.at, timeZone)}
                {item.unverified && ' · verify in game, placeholder schedule'}
                {!item.cancelled && prep && ` · prep ${prep} ready`}
            </Typography>
        </Box>
    </Box>
);

const Week = ({ workspaceId }: { workspaceId: Guid }) => {
    const args = { workspaceId };
    const [timers] = TimersInWorkspace.use(args);
    const [reminders] = RemindersInWorkspace.use(args);
    const [mail] = MailExpiriesInWorkspace.use(args);
    const [goldGoals] = GoldGoalsInWorkspace.use(args);
    const [equipment] = EquipmentInWorkspace.use(args);
    const [{ repairThreshold }] = useState(() => readEquipmentAuditPreferences(workspaceId));
    const [raids] = RaidPlansInWorkspace.use(args);
    const prep = useLinkedRaidPrep(workspaceId);
    const prepByPlan = new Map(prep.map(summary => [summary.raidPlanId.toString(), `${summary.readyCount}/${summary.totalCount}`]));
    const [resets] = UpcomingResets.use();
    const [directory] = CharactersInWorkspace.use(args);
    const characters = useCharacterNames(workspaceId.toString());
    const filter = useCharacterFilter(characters);
    const now = useNow();
    const [startDate, setStartDate] = useState(today);
    const [timeZone, setTimeZone] = useState(browserZone);
    const [exportFailed, setExportFailed] = useState(false);

    const zoneOk = isValidZone(timeZone);
    const dateOk = /^\d{4}-\d{2}-\d{2}$/.test(startDate) && !Number.isNaN(new Date(`${startDate}T00:00:00Z`).getTime());
    const ready = timers.isSuccess && reminders.isSuccess && mail.isSuccess && goldGoals.isSuccess && raids.isSuccess && resets.isSuccess;

    const week = useMemo(() => {
        if (!zoneOk || !dateOk) return undefined;
        const regions = new Set(directory.data.map(character => character.region.toString()));
        const known = resets.data.filter(reset => regions.has(reset.region.toString()));
        return buildWeek(
            startDate,
            timeZone,
            [...toAgendaItems(timers.data, reminders.data, now, mail.data, equipment.data, repairThreshold), ...toGoldGoalAgendaItems(goldGoals.data[0]?.goals)]
                .filter(item => !filter.characterId || item.characterId === filter.characterId),
            known.length > 0 ? known : resets.data,
            raids.data.filter(plan => plan.workspaceId.toString() === workspaceId.toString()),
            id => characters.nameOf(id));
    }, [zoneOk, dateOk, startDate, timeZone, timers.data, reminders.data, mail.data, equipment.data, repairThreshold, goldGoals.data, raids.data,
        resets.data, directory.data, now, characters, workspaceId, filter.characterId]);

    const exportWeek = () => {
        if (!week) return;
        try {
            downloadWeekCalendar(week, new Date());
            setExportFailed(false);
        } catch {
            setExportFailed(true);
        }
    };

    return (
        <>
            <Alert severity='info'>
                A read-only view of what you already track: cooldowns, lockouts and reminders from Agenda and Professions, regional resets, raid plans and gold goal deadlines.
                Each entry keeps the status its own feature gives it; nothing is predicted. Days follow the time zone you choose, so a daylight saving change
                moves entries by their real instants. Resets show only the occurrences the reset schedule reports. Entries with no known time, including repair needs, are listed separately.
            </Alert>
            <Paper variant='outlined' component='section' aria-labelledby='week-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
                <Typography id='week-title' variant='h2' component='h2'>Seven days</Typography>
                <CharacterFilterSelect characters={characters} filter={filter} />
                {!equipment.isAuthorized && <Alert severity='warning'>You are not authorized to view equipment observations.</Alert>}
                {equipment.isAuthorized && !equipment.isSuccess && !equipment.isPerforming && <Alert severity='error'>Equipment observations could not be loaded.</Alert>}
                {filter.characterId && <Typography variant='caption' color='text.secondary'>Regional resets and raid plans are shared across characters and stay listed.</Typography>}
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'flex-start' }}>
                    <TextField label='Start date' type='date' size='small' value={startDate} onChange={event => setStartDate(event.target.value)}
                        error={!dateOk} helperText={dateOk ? undefined : 'Enter a valid date.'} slotProps={{ inputLabel: { shrink: true } }} />
                    <TextField label='Time zone' size='small' value={timeZone} onChange={event => setTimeZone(event.target.value.trim())}
                        error={!zoneOk} helperText={zoneOk ? 'For example, Europe/Paris.' : 'Enter a recognized time zone, such as UTC or America/New_York.'} />
                    <Button variant='outlined' disabled={!week || !ready} onClick={exportWeek}>Download week (.ics)</Button>
                </Box>
                {exportFailed && <Typography color='error' role='alert'>The calendar file could not be created.</Typography>}
                {week && (
                    <QueryState
                        isPerforming={timers.isPerforming || reminders.isPerforming || raids.isPerforming || resets.isPerforming}
                        hasData={timers.hasData && reminders.hasData && raids.hasData && resets.hasData}
                        isAuthorized={timers.isAuthorized && reminders.isAuthorized && raids.isAuthorized && resets.isAuthorized}
                        isSuccess={timers.isSuccess && reminders.isSuccess && raids.isSuccess && resets.isSuccess}
                        isEmpty={false}
                        emptyMessage=''>
                        {resets.data.some(reset => !reset.isVerified) && (
                            <Alert severity='warning'>Regional resets use a placeholder schedule that has not been confirmed for this game. Verify in game before planning around them.</Alert>
                        )}
                        {week.earlier.length > 0 && (
                            <Box component='section' aria-label='Before this week' sx={{ mt: 1 }}>
                                <Typography variant='h3' component='h3'>Before this week</Typography>
                                {week.earlier.map(item => <WeekRow key={item.key} item={item} timeZone={timeZone} prep={item.raidPlanId ? prepByPlan.get(item.raidPlanId) : undefined} showDate />)}
                            </Box>
                        )}
                        {week.days.map(day => (
                            <Box key={day.date} component='section' aria-label={dayTitle(day.date)} sx={{ mt: 1 }}>
                                <Typography variant='h3' component='h3'>{dayTitle(day.date)}</Typography>
                                {day.groups.length === 0 && <Typography variant='body2' color='text.secondary'>Nothing scheduled.</Typography>}
                                {day.groups.map(group => (
                                    <Box key={group.key} sx={{ ml: 1 }}>
                                        <Typography variant='subtitle2' component='h4' color='text.secondary'>{group.title}</Typography>
                                        {group.items.map(item => <WeekRow key={item.key} item={item} timeZone={timeZone} prep={item.raidPlanId ? prepByPlan.get(item.raidPlanId) : undefined} />)}
                                    </Box>
                                ))}
                            </Box>
                        ))}
                        {week.unknown.length > 0 && (
                            <Box component='section' aria-label='No known time' sx={{ mt: 1 }}>
                                <Typography variant='h3' component='h3'>No known time</Typography>
                                {week.unknown.map(item => (
                                    <Typography key={item.key} variant='body2'>{item.ownerTitle} · {item.title} · {item.sourceLabel} · {item.statusLabel}</Typography>
                                ))}
                            </Box>
                        )}
                    </QueryState>
                )}
            </Paper>
        </>
    );
};

export const WeekPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>Agenda: week</Typography>
            <Link component={RouterLink} to='/agenda' sx={{ alignSelf: 'flex-start' }}>Back to the agenda</Link>
            {selected
                ? <Week key={selected.id.toString()} workspaceId={selected.id} />
                : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'No workspace yet.'}</Typography>}
        </Box>
    );
};
