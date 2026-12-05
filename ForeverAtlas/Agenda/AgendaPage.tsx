// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Chip, Link, Paper, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { useAgendaItems } from './useAgendaItems';
import { AgendaDownload } from './Export/Upcoming/AgendaDownload';
import { RaidPrepDownload } from '../Progression/RaidPrep/Export/RaidPrepDownload';
import { RemoveCharacterTimer } from './Timers/Removing/Removing';
import { SnoozeReminder } from './Reminders/Snoozing/Snoozing';
import { CompleteReminder } from './Reminders/Completing/Completing';
import { AdvanceReminder } from './Reminders/Advancing/Advancing';
import { Reminder } from './Reminders/Listing/Listing';
import { TimerSource } from './Timers/TimerSource';
import { InstanceTracker } from './Instances/InstanceTracker';
import { WorldBuffsSection } from './WorldBuffs/WorldBuffsSection';
import { SetTimerForm } from './Timers/Setting/SetTimerForm';
import { CreateReminderForm } from './Reminders/Creating/CreateReminderForm';
import { RegionalResets } from './Resets/Upcoming/RegionalResets';
import { AgendaItem, AgendaState, formatUntil, groupByCharacter, groupByTime, reminderDueAt } from './agendaItems';
import { agendaText, AgendaText } from './agendaText';
import { fillTemplate } from '../Localization/fillTemplate';
import { useNow } from './useNow';
import { QueryState } from '../Design/QueryState';
import { designText } from '../Design/designText';
import { formatRelative } from '../Design/format';
import { useCharacterNames } from '../Farming/useCharacterNames';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { CommandRunner, useCommandRunner } from '../Farming/useCommandRunner';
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

const agendaDetail = (item: AgendaItem, now: Date, text: AgendaText, locale: string) => {
    if (item.type === 'repair' || item.type === 'sentMail') return item.detail;
    const timer = item.timer;
    const detail = timer?.isProfessionRecord ? text.row.professionGroup : item.detail;
    const when = item.at ? `${formatInstant(item.at, text.until.unknown, locale)} (${formatUntil(item.at, now, text.until)})` : text.row.readyUnknown;
    if (!timer) return `${detail} · ${when}`;
    if (timer.source === TimerSource.observed) {
        const difficulty = timer.difficulty ? fillTemplate(text.row.difficulty, { difficulty: timer.difficulty }) : '';
        return `${detail}${difficulty} · ${when} · ${fillTemplate(text.row.observedBy, { provenance: timer.provenance ?? text.row.defaultProvenance, when: formatRelative(timer.recordedAt, now, locale) })}`;
    }
    const source = fillTemplate(timer.isProfessionRecord ? text.row.recordedInProfessions : text.row.enteredByHand, { when: formatRelative(timer.recordedAt, now, locale) });
    const superseded = timer.supersededByObserved ? text.row.superseded : '';
    return `${detail} · ${when} · ${source}${superseded}`;
};

const ReminderActions = ({ reminder, runner }: { reminder: Reminder; runner: CommandRunner }) => {
    const [snooze] = SnoozeReminder.use();
    const [complete] = CompleteReminder.use();
    const [advance] = AdvanceReminder.use();
    const { row: text } = useTranslation(agendaText);

    const repeating = !!reminder.recurrence;
    const occurrenceDueAt = new Date(reminder.dueAt);
    const snoozeFor = (hours: number) => runner.run(() => {
        const startingAt = repeating ? Math.max(Date.now(), reminderDueAt(reminder).getTime()) : Date.now();
        snooze.reminderId = reminder.id as never;
        snooze.until = new Date(startingAt + hours * 3600000);
        snooze.occurrenceDueAt = repeating ? occurrenceDueAt : undefined;
        return snooze.execute();
    });
    const advanceOccurrence = (skip: boolean, clickCount: number) => {
        // A rapid second click can reach this button after the next occurrence has rendered.
        if (runner.busy || clickCount > 1) return;
        return runner.run(() => {
            advance.reminderId = reminder.id as never;
            advance.occurrenceDueAt = occurrenceDueAt;
            advance.skip = skip;
            return advance.execute();
        });
    };
    const closeReminder = () => runner.run(() => {
        complete.reminderId = reminder.id as never;
        return complete.execute();
    });

    return (
        <>
            <Button size='small' disabled={runner.busy} onClick={() => snoozeFor(1)}>{text.snooze1h}</Button>
            <Button size='small' disabled={runner.busy} onClick={() => snoozeFor(24)}>{text.snooze1d}</Button>
            {repeating ? (
                <>
                    <Button size='small' variant='outlined' disabled={runner.busy} onClick={event => advanceOccurrence(false, event.detail)}>{text.done}</Button>
                    <Button size='small' disabled={runner.busy} onClick={event => advanceOccurrence(true, event.detail)}>{text.skipOnce}</Button>
                    <Button size='small' disabled={runner.busy} onClick={closeReminder}>{text.stopRepeating}</Button>
                </>
            ) : <Button size='small' variant='outlined' disabled={runner.busy} onClick={closeReminder}>{text.done}</Button>}
        </>
    );
};

const AgendaRow = ({ item, now, owner }: { item: AgendaItem; now: Date; owner?: string }) => {
    const [remove] = RemoveCharacterTimer.use();
    const runner = useCommandRunner();
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', py: 0.75, borderTop: 1, borderColor: 'divider' }}>
            <Chip size='small' variant='outlined' color={stateColors[item.state]} label={text.states[item.state]} sx={{ minWidth: { xs: 0, sm: 110 } }} />
            <Box sx={{ flexGrow: 1, minWidth: { xs: 0, sm: 220 }, flexBasis: { xs: '100%', sm: 'auto' }, overflowWrap: 'anywhere' }}>
                <Typography>{owner ? `${owner} · ` : ''}{item.title}</Typography>
                <Typography variant='caption' color='text.secondary' component='div'>
                    {agendaDetail(item, now, text, locale)}
                </Typography>
            </Box>
            {item.timer && !item.timer.isProfessionRecord && item.timer.source !== TimerSource.observed && <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => { remove.timerId = item.timer!.id as never; return remove.execute(); })}>{text.row.remove}</Button>}
            {item.reminder && <ReminderActions reminder={item.reminder} runner={runner} />}
            {item.type === 'goldGoal' && <Button size='small' component={RouterLink} to='/ledger'>{text.row.openGoldGoals}</Button>}
            {runner.error && <Typography variant='caption' color='error' sx={{ width: '100%' }}>{runner.error}</Typography>}
        </Box>
    );
};

const Agenda = ({ workspaceId }: { workspaceId: string }) => {
    const [directory] = CharactersInWorkspace.use({ workspaceId: workspaceId as never });
    const text = useTranslation(agendaText);
    const { page } = text;
    const { emptyState } = useTranslation(designText);
    const characters = useCharacterNames(workspaceId);
    const now = useNow();
    const { items: allItems, timers, reminders, equipment } = useAgendaItems(workspaceId, now);
    const [grouping, setGrouping] = useState<'time' | 'character'>('time');

    const filter = useCharacterFilter(characters);
    const items = useMemo(() => filter.characterId ? allItems.filter(item => item.characterId === filter.characterId) : allItems, [allItems, filter.characterId]);
    const groups = grouping === 'time' ? groupByTime(items, now, text) : groupByCharacter(items, id => characters.nameOf(id));
    const regions = useMemo(() => [...new Set(directory.data.map(character => character.region.toString()))], [directory.data]);

    return (
        <>
            <Alert severity='info'>
                {page.timersNote}
            </Alert>
            <Link component={RouterLink} to='/agenda/week' sx={{ alignSelf: 'flex-start' }}>{page.weekLink}</Link>
            <Paper variant='outlined' component='section' aria-labelledby='agenda-list-title' sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 1 }}>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'center' }}>
                    <Typography id='agenda-list-title' variant='h2' component='h2' sx={{ flexGrow: 1 }}>{page.listTitle}</Typography>
                    <ToggleButtonGroup size='small' exclusive value={grouping} onChange={(_, value) => value && setGrouping(value)} aria-label={page.groupBy}>
                        <ToggleButton value='time'>{page.byTime}</ToggleButton>
                        <ToggleButton value='character'>{page.byCharacter}</ToggleButton>
                    </ToggleButtonGroup>
                </Box>
                <CharacterFilterSelect characters={characters} filter={filter} />
                {!equipment.isAuthorized && <Alert severity='warning'>{page.equipmentUnauthorized}</Alert>}
                {equipment.isAuthorized && !equipment.isSuccess && !equipment.isPerforming && <Alert severity='error'>{page.equipmentFailed}</Alert>}
                <QueryState
                    isPerforming={timers.isPerforming || reminders.isPerforming}
                    hasData={timers.hasData && reminders.hasData}
                    isAuthorized={timers.isAuthorized && reminders.isAuthorized}
                    isSuccess={timers.isSuccess && reminders.isSuccess}
                    isEmpty={items.length === 0}
                    emptyReason={allItems.length > 0 && filter.characterId ? 'filtered' : undefined}
                    emptyMessage={allItems.length > 0 && filter.characterId ? undefined : page.empty}
                    emptyAction={{ label: emptyState.filteredAction, onClick: () => filter.set(undefined) }}>
                    {groups.map(group => (
                        <Box key={group.key} component='section' aria-label={group.title} sx={{ mt: 1 }}>
                            <Typography variant='subtitle2' component='h3' color='text.secondary'>{group.title}</Typography>
                            {group.items.map(item => <AgendaRow key={item.key} item={item} now={now} owner={grouping === 'time' ? characters.nameOf(item.characterId) : undefined} />)}
                        </Box>
                    ))}
                </QueryState>
            </Paper>
            <Paper variant='outlined' component='section' aria-labelledby='agenda-add-title' sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 2 }}>
                <Typography id='agenda-add-title' variant='h2' component='h2'>{page.addTitle}</Typography>
                {characters.options.length === 0
                    ? <Typography color='text.secondary'>{page.noCharacters}</Typography>
                    : <SetTimerForm workspaceId={workspaceId} characters={characters} />}
                <CreateReminderForm workspaceId={workspaceId} characters={characters} />
            </Paper>
            <AgendaDownload workspaceId={workspaceId} />
            <RaidPrepDownload workspaceId={workspaceId} />
            <Link component={RouterLink} to='/settings#browser-notifications' sx={{ alignSelf: 'flex-start' }}>{page.notificationSettings}</Link>
            <InstanceTracker workspaceId={workspaceId} characters={characters} now={now} />
            <WorldBuffsSection workspaceId={workspaceId} characters={characters} now={now} />
            <RegionalResets regions={regions} now={now} />
        </>
    );
};

export const AgendaPage = () => {
    const { page } = useTranslation(agendaText);
    const { selected, isLoading } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{page.title}</Typography>
            {selected
                ? <Agenda key={selected.id.toString()} workspaceId={selected.id.toString()} />
                : <Typography color='text.secondary'>{isLoading ? page.loading : page.noWorkspace}</Typography>}
        </Box>
    );
};
