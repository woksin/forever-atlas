// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, evidenceAgeMarkers, type EvidenceSource } from '../Design/evidence';
import { useEvidenceAgeLimits } from '../Design/EvidenceAgeContext';
import { useMemo, useState } from 'react';
import { Link as RouterLink } from 'react-router-dom';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Checkbox, Chip, Link, Paper, ToggleButton, ToggleButtonGroup, Typography } from '@mui/material';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { forActiveGoalOwners, treeGoalProgress, workspaceGoalOverview } from '../Goals/goalProgress';
import { GoalTreeInWorkspace } from '../Goals/Tree/Overview/Overview';
import { goalTreeText } from '../Goals/Tree/goalTreeText';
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
import { dungeonPartyPath } from './DungeonParty/Planning/DungeonPartyPage';
import { dungeonPartyText } from './DungeonParty/Planning/dungeonPartyText';
import { LockoutMatrixPanel } from './Lockouts/Matrix/LockoutMatrixPanel';
import { BossAttemptsPanel } from './Lockouts/BossAttempts/BossAttemptsPanel';
import { WorldBuffsSection } from './WorldBuffs/WorldBuffsSection';
import { SetTimerForm } from './Timers/Setting/SetTimerForm';
import { CreateReminderForm } from './Reminders/Creating/CreateReminderForm';
import { ReminderBulkEdit } from './Reminders/ReminderBulkEdit';
import { BulkSelection, useBulkSelection } from '../Design/BulkEdit/bulkEdit';
import { RealmClockSection } from './RealmClock/Reading/RealmClock';
import { RegionalResets } from './Resets/Upcoming/RegionalResets';
import { PvpProgressPanel } from '../Progression/Pvp/Overview/PvpProgressPanel';
import { PrepWindowsPanel } from './EventPrep/PrepWindowsPanel';
import { PvpBonusWeekNotePanel } from './Pvp/NoteSetting/PvpBonusWeekNotePanel';
import { AgendaItem, AgendaState, formatUntil, groupByCharacter, groupByTime, reminderDueAt } from './agendaItems';
import { repeatablesText } from './Repeatables/repeatablesText';
import { agendaText, AgendaText } from './agendaText';
import { toAccountGoalAgendaItems } from './goalAgendaItems';
import { fillTemplate } from '../Localization/fillTemplate';
import { useNow } from './useNow';
import { QueryState } from '../Design/QueryState';
import { designText } from '../Design/designText';
import { formatRelative } from '../Design/format';
import { type CharacterNames, useCharacterNames } from '../Farming/useCharacterNames';
import { useCharacterFilter } from '../Characters/Filter/useCharacterFilter';
import { CharacterFilterSelect } from '../Characters/Filter/CharacterFilterSelect';
import { CommandRunner, useCommandRunner } from '../Farming/useCommandRunner';
import { formatInstant } from '../Farming/money';
import { EntityCardTrigger } from '../Layout/Cards/EntityCard';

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
    if (item.type === 'repair' || item.type === 'sentMail' || item.type === 'tradeWindow') return item.detail;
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

const agendaOwner = (item: AgendaItem, characters: CharacterNames) =>
    item.ownerIds && item.ownerIds.length > 1
        ? item.ownerIds.map(owner => characters.nameOf(owner)).join(', ')
        : characters.nameOf(item.characterId);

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

/** The goal id of a tree goal's agenda key (`account-goal:<id>`); undefined for any other key. */
const accountGoalId = (key: string) => key.startsWith('account-goal:') ? key.slice('account-goal:'.length) : undefined;

const AgendaRow = ({ item, now, owner, workspaceId, selection }: { item: AgendaItem; now: Date; owner?: string; workspaceId: string; selection: BulkSelection }) => {
    const [remove] = RemoveCharacterTimer.use();
    const runner = useCommandRunner();
    const text = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const limits = useEvidenceAgeLimits();
    const source: EvidenceSource | undefined = item.timer ? 'recordedTimer' : item.mail ? 'mailbox' : item.type === 'repair' ? 'characterSection' : undefined;
    const age = source ? assessEvidenceAge(item.evidenceAt, source, limits, now) : undefined;
    const displayState = age?.custom && age.stale ? 'stale'
        : age?.custom && item.state === 'stale' && !age.stale && (!item.mail || !item.at || item.at > now) ? 'unknown' : item.state;
    const details = [agendaDetail(item, now, text, locale), ...(age ? evidenceAgeMarkers(age, locale) : [])].join(' · ');
    const goalId = item.type === 'accountGoal' ? accountGoalId(item.key) : undefined;

    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, alignItems: 'center', py: 0.75, borderTop: 1, borderColor: 'divider' }}>
            {/* Only reminders are the player's own rows here; timers, mail and goals are observed or edited elsewhere. */}
            {item.reminder && (
                <Checkbox size='small' sx={{ p: 0.25 }} disabled={runner.busy} checked={selection.has(item.reminder.id.toString())}
                    onChange={() => selection.toggle(item.reminder!.id.toString())}
                    slotProps={{ input: { 'aria-label': fillTemplate(text.bulk.select, { name: item.title }) } }} />
            )}
            <Chip size='small' variant='outlined' color={stateColors[displayState]} label={displayState === item.state && item.stateLabel ? item.stateLabel : text.states[displayState]} sx={{ minWidth: { xs: 0, sm: 110 } }} />
            <Box sx={{ flexGrow: 1, minWidth: { xs: 0, sm: 220 }, flexBasis: { xs: '100%', sm: 'auto' }, overflowWrap: 'anywhere' }}>
                <Typography>
                    {owner && <>{owner}{item.characterId && <EntityCardTrigger entity={{ kind: 'character', id: item.characterId }} name={owner} />}{' · '}</>}
                    {item.title}
                    {item.timer && <EntityCardTrigger entity={{ kind: 'timer', id: item.timer.id.toString(), characterId: item.timer.characterId.toString() }} name={item.title} />}
                    {goalId && <EntityCardTrigger entity={{ kind: 'goal', id: goalId }} name={item.title} />}
                </Typography>
                <Typography variant='caption' color='text.secondary' component='div'>
                    {details}
                </Typography>
            </Box>
            {item.timer && !item.timer.isProfessionRecord && item.timer.source !== TimerSource.observed && <Button size='small' disabled={runner.busy} onClick={() => runner.run(() => { remove.timerId = item.timer!.id as never; return remove.execute(); })}>{text.row.remove}</Button>}
            {item.reminder && <ReminderActions reminder={item.reminder} runner={runner} />}
            {item.type === 'goldGoal' && <Button size='small' component={RouterLink} to='/ledger'>{text.row.openGoldGoals}</Button>}
            {item.type === 'accountGoal' && <Button size='small' component={RouterLink} to={`/goals?workspace=${workspaceId}`}>{text.row.openAccountGoals}</Button>}
            {runner.error && <Typography variant='caption' color='error' sx={{ width: '100%' }}>{runner.error}</Typography>}
        </Box>
    );
};

const Agenda = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const id = Guid.parse(workspaceId);
    const [directory] = CharactersInWorkspace.use({ workspaceId: id });
    const [trees] = GoalTreeInWorkspace.use({ workspaceId: id });
    const { state: goalStates } = useTranslation(goalTreeText);
    const text = useTranslation(agendaText);
    const { page } = text;
    const repeatables = useTranslation(repeatablesText);
    const { title: dungeonPartyTitle } = useTranslation(dungeonPartyText);
    const { emptyState } = useTranslation(designText);
    const characters = useCharacterNames(workspaceId);
    const now = useNow();
    const { items: agendaItems, timers, reminders, equipment, tradeWindows } = useAgendaItems(id, now);
    const tree = workspaceGoalOverview(trees, id);
    const activeIds = useMemo(() => new Set(directory.data
        .filter(owner => owner.workspaceId.toString() === workspaceId)
        .map(owner => owner.id.toString())), [directory.data, workspaceId]);
    const allItems = useMemo(() => [
        ...agendaItems.filter(item => item.type !== 'goldGoal' || !item.characterId || activeIds.has(item.characterId)),
        ...toAccountGoalAgendaItems(forActiveGoalOwners(tree?.goals.map(treeGoalProgress) ?? [], activeIds), now, text, goalStates),
    ], [agendaItems, tree, activeIds, now, text, goalStates]);
    const [grouping, setGrouping] = useState<'time' | 'character'>('time');
    const selection = useBulkSelection();

    const filter = useCharacterFilter(characters);
    const { characterId } = filter;
    const items = characterId ? allItems.filter(item => item.characterId === characterId || item.ownerIds?.includes(characterId)) : allItems;
    const shownReminders = items.flatMap(item => item.reminder ? [item.reminder] : []);
    const groups = grouping === 'time' ? groupByTime(items, now, text) : groupByCharacter(items, id => characters.nameOf(id));
    const regions = useMemo(() => [...new Set(directory.data.map(character => character.region.toString()))], [directory.data]);

    return (
        <>
            <Alert severity='info'>
                {page.timersNote}
            </Alert>
            <Link component={RouterLink} to='/agenda/week' sx={{ alignSelf: 'flex-start' }}>{page.weekLink}</Link>
            <Link component={RouterLink} to={`${dungeonPartyPath}?workspace=${workspaceId}`} sx={{ alignSelf: 'flex-start' }}>{dungeonPartyTitle}</Link>
            <Link component={RouterLink} to={`/agenda/repeatables?workspace=${workspaceId}`} sx={{ alignSelf: 'flex-start' }}>{repeatables.title}</Link>
            <Paper variant='outlined' component='section' aria-labelledby='agenda-list-title' sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 1 }}>
                <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'center' }}>
                    <Typography id='agenda-list-title' variant='h2' component='h2' sx={{ flexGrow: 1 }}>{page.listTitle}</Typography>
                    <ToggleButtonGroup size='small' exclusive value={grouping} onChange={(_, value) => value && setGrouping(value)} aria-label={page.groupBy}>
                        <ToggleButton value='time'>{page.byTime}</ToggleButton>
                        <ToggleButton value='character'>{page.byCharacter}</ToggleButton>
                    </ToggleButtonGroup>
                </Box>
                <CharacterFilterSelect characters={characters} filter={filter} />
                <ReminderBulkEdit workspaceId={id} reminders={shownReminders} selection={selection} characters={characters} />
                {!trees.isAuthorized && <Alert severity='warning'>{page.accountGoalsUnauthorized}</Alert>}
                {trees.isAuthorized && !trees.isSuccess && !trees.isPerforming && <Alert severity='error'>{page.accountGoalsFailed}</Alert>}
                {!equipment.isAuthorized && <Alert severity='warning'>{page.equipmentUnauthorized}</Alert>}
                {equipment.isAuthorized && !equipment.isSuccess && !equipment.isPerforming && <Alert severity='error'>{page.equipmentFailed}</Alert>}
                {!tradeWindows.isAuthorized && <Alert severity='warning'>{page.tradeWindowsUnauthorized}</Alert>}
                {tradeWindows.isAuthorized && !tradeWindows.isSuccess && !tradeWindows.isPerforming && <Alert severity='error'>{page.tradeWindowsFailed}</Alert>}
                <QueryState
                    isPerforming={timers.isPerforming || reminders.isPerforming || (allItems.length === 0 && (trees.isPerforming || tradeWindows.isPerforming))}
                    hasData={timers.hasData && reminders.hasData && (allItems.length > 0 || (!trees.isPerforming && !tradeWindows.isPerforming))}
                    isAuthorized={timers.isAuthorized && reminders.isAuthorized}
                    isSuccess={timers.isSuccess && reminders.isSuccess}
                    isEmpty={items.length === 0}
                    emptyReason={allItems.length > 0 && filter.characterId ? 'filtered' : undefined}
                    emptySection='agenda'
                    emptyMessage={allItems.length > 0 && filter.characterId ? undefined : page.empty}
                    emptyAction={{ label: emptyState.filteredAction, onClick: () => filter.set(undefined) }}>
                    {groups.map(group => (
                        <Box key={group.key} component='section' aria-label={group.title} sx={{ mt: 1 }}>
                            <Typography variant='subtitle2' component='h3' color='text.secondary'>{group.title}</Typography>
                            {group.items.map(item => <AgendaRow
                                key={item.key} item={item} now={now} workspaceId={workspaceId} selection={selection}
                                owner={grouping === 'time' ? agendaOwner(item, characters) : undefined} />)}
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
            {!isDemo && <PrepWindowsPanel workspaceId={id} now={now} />}
            <AgendaDownload workspaceId={workspaceId} />
            <RaidPrepDownload workspaceId={workspaceId} />
            <Link component={RouterLink} to='/settings#browser-notifications' sx={{ alignSelf: 'flex-start' }}>{page.notificationSettings}</Link>
            <LockoutMatrixPanel workspaceId={id} now={now} />
            {!isDemo && <BossAttemptsPanel key={workspaceId} workspaceId={id} characterId={characters.options.find(option => option.id === characterId)?.id}
                characters={characters.options} />}
            <InstanceTracker workspaceId={workspaceId} characters={characters} now={now} />
            <WorldBuffsSection workspaceId={workspaceId} characters={characters} now={now} />
            <RealmClockSection workspaceId={workspaceId} now={now} />
            <RegionalResets regions={regions} now={now} />
            {!isDemo && <>
                <PvpProgressPanel workspaceId={id} agenda />
                <PvpBonusWeekNotePanel workspaceId={id} />
            </>}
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
                ? <Agenda key={selected.id.toString()} workspaceId={selected.id.toString()} isDemo={selected.isDemo} />
                : <Typography color='text.secondary'>{isLoading ? page.loading : page.noWorkspace}</Typography>}
        </Box>
    );
};
