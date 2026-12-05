// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, Chip, Link, Paper, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { GoldGoalsInWorkspace } from '../Goals/Gold/Progress/Progress';
import { EquipmentInWorkspace } from '../Characters/Roster/Detail/EquipmentQuery';
import { readEquipmentAuditPreferences } from '../Characters/Equipment/Audit/equipmentPreferences';
import { TimersInWorkspace } from './Timers/Listing/Listing';
import { RemindersInWorkspace } from './Reminders/Listing/Listing';
import { MailExpiriesInWorkspace } from './Mailbox/Expiring/Expiring';
import { AgendaNotificationSettings } from './Notifications/AgendaNotificationSettings';
import { AgendaDownload } from './Export/Upcoming/AgendaDownload';
import { useAgendaNotifications } from './Notifications/useAgendaNotifications';
import { RemoveCharacterTimer } from './Timers/Removing/Removing';
import { SnoozeReminder } from './Reminders/Snoozing/Snoozing';
import { CompleteReminder } from './Reminders/Completing/Completing';
import { TimerSource } from './Timers/TimerSource';
import { InstanceTracker } from './Instances/InstanceTracker';
import { SetTimerForm } from './Timers/Setting/SetTimerForm';
import { CreateReminderForm } from './Reminders/Creating/CreateReminderForm';
import { RegionalResets } from './Resets/Upcoming/RegionalResets';
import { AgendaItem, AgendaState, formatUntil, groupByCharacter, groupByTime, stateLabels, toAgendaItems, toGoldGoalAgendaItems } from './agendaItems';
import { useNow } from './useNow';
import { QueryState } from '../Design/QueryState';
import { formatRelative } from '../Design/format';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { useCommandRunner } from '../Farming/useCommandRunner';
import { formatInstant } from '../Farming/money';

const stateColors: Record<AgendaState, 'success' | 'info' | 'default' | 'warning' | 'error'> = {
    ready: 'success',
    inferred: 'info',
    notReady: 'default',
    unknown: 'default',
    stale: 'warning',
    due: 'error',
    upcoming: 'default',
    onTrack: 'success',
    behind: 'warning',
};

const agendaDetail = (item: AgendaItem, now: Date) => {
    if (item.type === 'repair') return item.detail;
    const timer = item.timer;
    const detail = timer?.isProfessionRecord ? 'Profession cooldown group' : item.detail;
    const when = item.at ? `${formatInstant(item.at)} (${formatUntil(item.at, now)})` : 'ready time unknown';
    if (!timer) return `${detail} · ${when}`;
    if (timer.source === TimerSource.observed) {
        const difficulty = timer.difficulty ? ` · ${timer.difficulty}` : '';
        return `${detail}${difficulty} · ${when} · observed by ${timer.provenance ?? 'an import'} ${formatRelative(timer.recordedAt, now)}`;
    }
    const source = timer.isProfessionRecord ? 'recorded by hand in Professions' : 'entered by hand';
    const superseded = timer.supersededByObserved ? ' · an observed lockout for this instance is shown too and wins over this entry' : '';
    return `${detail} · ${when} · ${source} ${formatRelative(timer.recordedAt, now)}${superseded}`;
};

const AgendaRow = ({ item, now, owner }: { item: AgendaItem; now: Date; owner?: string }) => {
    const [remove] = RemoveCharacterTimer.use();
    const [snooze] = SnoozeReminder.use();
    const [complete] = CompleteReminder.use();
    const runner = useCommandRunner();

    const snoozeFor = (hours: number) => runner.run(() => {
        snooze.reminderId = item.reminder!.id as never;
        snooze.until = new Date(Date.now() + hours * 3600000);
        return snooze.execute();
    });

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', py: 0.75, borderTop: 1, borderColor: 'divider' }}>
            <Chip size='small' variant='outlined' color={stateColors[item.state]} label={stateLabels[item.state]} sx={{ minWidth: 110 }} />
            <Box sx={{ flexGrow: 1, minWidth: 220 }}>
                <Typography>{owner ? `${owner} · ` : ''}{item.title}</Typography>
                <Typography variant='caption' color='text.secondary' component='div'>
                    {agendaDetail(item, now)}
                </Typography>
            </Box>
            {item.timer && !item.timer.isProfessionRecord && item.timer.source !== TimerSource.observed && <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => { remove.timerId = item.timer!.id as never; return remove.execute(); })}>Remove</Button>}
            {item.reminder && (
                <>
                    <Button size='small' disabled={runner.busy} onClick={() => snoozeFor(1)}>Snooze 1h</Button>
                    <Button size='small' disabled={runner.busy} onClick={() => snoozeFor(24)}>Snooze 1d</Button>
                    <Button size='small' variant='outlined' disabled={runner.busy} onClick={() => runner.run(() => { complete.reminderId = item.reminder!.id as never; return complete.execute(); })}>Done</Button>
                </>
            )}
            {item.type === 'goldGoal' && <Button size='small' component={RouterLink} to='/ledger'>Open gold goals</Button>}
            {runner.error && <Typography variant='caption' color='error' sx={{ width: '100%' }}>{runner.error}</Typography>}
        </Box>
    );
};

const Agenda = ({ workspaceId }: { workspaceId: string }) => {
    const args = { workspaceId: workspaceId as never };
    const [timers] = TimersInWorkspace.use(args);
    const [reminders] = RemindersInWorkspace.use(args);
    const [mail] = MailExpiriesInWorkspace.use(args);
    const [goldGoals] = GoldGoalsInWorkspace.use(args);
    const [equipment] = EquipmentInWorkspace.use(args);
    const [{ repairThreshold }] = useState(() => readEquipmentAuditPreferences(workspaceId));
    const [directory] = CharactersInWorkspace.use(args);
    const characters = useCharacterNames(workspaceId);
    const now = useNow();
    const [grouping, setGrouping] = useState<'time' | 'character'>('time');

    const filter = useCharacterFilter(characters);
    const allItems = useMemo(() => [
        ...toAgendaItems(timers.data, reminders.data, now, mail.data, equipment.data, repairThreshold),
        ...toGoldGoalAgendaItems(goldGoals.data[0]?.goals),
    ], [timers.data, reminders.data, mail.data, equipment.data, repairThreshold, goldGoals.data, now]);
    const items = useMemo(() => filter.characterId ? allItems.filter(item => item.characterId === filter.characterId) : allItems, [allItems, filter.characterId]);
    const notifications = useAgendaNotifications(workspaceId, allItems, now, characters.nameOf);
    const groups = grouping === 'time' ? groupByTime(items, now) : groupByCharacter(items, id => characters.nameOf(id));
    const regions = useMemo(() => [...new Set(directory.data.map(character => character.region.toString()))], [directory.data]);

    return (
        <>
            <Alert severity='info'>
                Timers reflect what you recorded in Agenda or Professions, not live game data. A Professions record takes precedence over
                an Agenda cooldown with the same character and shared group. "Ready (inferred)" means the ready time passed after your last
                entry; "Stale" means more than seven days have passed since the later of the ready time and the recorded time.
                Repair needs reflect the last equipment snapshot and your repair threshold preference; these snapshots go stale after seven days.
            </Alert>
            <Link component={RouterLink} to='/agenda/week' sx={{ alignSelf: 'flex-start' }}>See the next seven days</Link>
            <Paper variant='outlined' component='section' aria-labelledby='agenda-list-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'center' }}>
                    <Typography id='agenda-list-title' variant='h2' component='h2' sx={{ flexGrow: 1 }}>Cooldowns, lockouts and reminders</Typography>
                    <ToggleButtonGroup size='small' exclusive value={grouping} onChange={(_, value) => value && setGrouping(value)} aria-label='Group agenda by'>
                        <ToggleButton value='time'>By time</ToggleButton>
                        <ToggleButton value='character'>By character</ToggleButton>
                    </ToggleButtonGroup>
                </Box>
                <CharacterFilterSelect characters={characters} filter={filter} />
                {!equipment.isAuthorized && <Alert severity='warning'>You are not authorized to view equipment observations.</Alert>}
                {equipment.isAuthorized && !equipment.isSuccess && !equipment.isPerforming && <Alert severity='error'>Equipment observations could not be loaded.</Alert>}
                <QueryState
                    isPerforming={timers.isPerforming || reminders.isPerforming}
                    hasData={timers.hasData && reminders.hasData}
                    isAuthorized={timers.isAuthorized && reminders.isAuthorized}
                    isSuccess={timers.isSuccess && reminders.isSuccess}
                    isEmpty={items.length === 0}
                    emptyMessage='Nothing tracked yet. Add a cooldown, a lockout or a reminder below.'>
                    {groups.map(group => (
                        <Box key={group.key} component='section' aria-label={group.title} sx={{ mt: 1 }}>
                            <Typography variant='subtitle2' component='h3' color='text.secondary'>{group.title}</Typography>
                            {group.items.map(item => <AgendaRow key={item.key} item={item} now={now} owner={grouping === 'time' ? characters.nameOf(item.characterId) : undefined} />)}
                        </Box>
                    ))}
                </QueryState>
            </Paper>
            <Paper variant='outlined' component='section' aria-labelledby='agenda-add-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 2 }}>
                <Typography id='agenda-add-title' variant='h2' component='h2'>Add to the agenda</Typography>
                {characters.options.length === 0
                    ? <Typography color='text.secondary'>Cooldowns and lockouts belong to a character. Import an account or load the demo workspace first.</Typography>
                    : <SetTimerForm workspaceId={workspaceId} characters={characters} />}
                <CreateReminderForm workspaceId={workspaceId} characters={characters} />
            </Paper>
            <AgendaDownload workspaceId={workspaceId} />
            <AgendaNotificationSettings enabled={notifications.enabled} permission={notifications.permission} onEnable={notifications.enable} onDisable={notifications.disable} />
            <InstanceTracker workspaceId={workspaceId} characters={characters} now={now} />
            <RegionalResets regions={regions} now={now} />
        </>
    );
};

export const AgendaPage = () => {
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>Agenda</Typography>
            {selected
                ? <Agenda key={selected.id.toString()} workspaceId={selected.id.toString()} />
                : <Typography color='text.secondary'>{isLoading ? 'Loading…' : 'No workspace yet.'}</Typography>}
        </Box>
    );
};
