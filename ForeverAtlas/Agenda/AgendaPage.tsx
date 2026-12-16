// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { assessEvidenceAge, evidenceAgeMarkers, type EvidenceSource } from '../Design/evidence';
import { useEvidenceAgeLimits } from '../Design/EvidenceAgeContext';
import { useMemo, useState } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Button, Checkbox, Surface, ToggleGroup } from '@cratis/components/Common';
import { Message, Tag, type TagSeverity } from '@cratis/components/Display';
import { AtlasLink, AtlasLinkButton } from '../Design/AtlasLink';
import './agenda.css';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { forActiveGoalOwners, treeGoalProgress, workspaceGoalOverview } from '../Goals/goalProgress';
import { GoalTreeInWorkspace } from '../Goals/Tree/Overview/Overview';
import { goalTreeText } from '../Goals/Tree/goalTreeText';
import { useAgendaItems } from './useAgendaItems';
import { AgendaDownload } from './Export/Upcoming/AgendaDownload';
import { agendaCalendarAnchor } from './Export/Calendar/AgendaCalendarExport';
import { agendaCalendarText } from './Export/Calendar/agendaCalendarText';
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
import { LentAndOwedPanel } from './LentAndOwed/LentAndOwedPanel';
import { RunRosterPanel } from './RunRoster/RunRosterPanel';
import { hasDirectLoopbackSession, hasHostCodeSession } from '../Security/localSession';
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
import { farmingText } from '../Farming/farmingText';
import { AgendaRowViewModel } from './AgendaRowViewModel';
import { formatInstant } from '../Farming/money';
import { EntityCardTrigger } from '../Layout/Cards/EntityCard';

const stateColors: Record<AgendaState, TagSeverity> = {
    ready: 'success',
    inferred: 'info',
    notReady: 'secondary',
    unknown: 'secondary',
    stale: 'warn',
    due: 'danger',
    upcoming: 'secondary',
    onTrack: 'success',
    behind: 'warn',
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

const ReminderActions = ({ reminder, runner }: { reminder: Reminder; runner: AgendaRowViewModel }) => {
    const [snooze] = SnoozeReminder.use();
    const [complete] = CompleteReminder.use();
    const [advance] = AdvanceReminder.use();
    const { row: text } = useTranslation(agendaText);
    const { common } = useTranslation(farmingText);

    const repeating = !!reminder.recurrence;
    const occurrenceDueAt = new Date(reminder.dueAt);
    const snoozeFor = (hours: number) => {
        const startingAt = repeating ? Math.max(Date.now(), reminderDueAt(reminder).getTime()) : Date.now();
        return runner.snooze(snooze, reminder.id, new Date(startingAt + hours * 3600000), repeating ? occurrenceDueAt : undefined, common.saveFailed);
    };
    const advanceOccurrence = (skip: boolean, clickCount: number) => {
        // A rapid second click can reach this button after the next occurrence has rendered.
        if (runner.busy || clickCount > 1) return;
        return runner.advance(advance, reminder.id, occurrenceDueAt, skip, common.saveFailed);
    };
    const closeReminder = () => runner.complete(complete, reminder.id, common.saveFailed);

    return (
        <>
            <Button size='small' variant='ghost' disabled={runner.busy} onClick={() => snoozeFor(1)}>{text.snooze1h}</Button>
            <Button size='small' variant='ghost' disabled={runner.busy} onClick={() => snoozeFor(24)}>{text.snooze1d}</Button>
            {repeating ? (
                <>
                    <Button size='small' variant='outline' disabled={runner.busy} onClick={event => advanceOccurrence(false, event.detail)}>{text.done}</Button>
                    <Button size='small' variant='ghost' disabled={runner.busy} onClick={event => advanceOccurrence(true, event.detail)}>{text.skipOnce}</Button>
                    <Button size='small' variant='ghost' disabled={runner.busy} onClick={closeReminder}>{text.stopRepeating}</Button>
                </>
            ) : <Button size='small' variant='outline' disabled={runner.busy} onClick={closeReminder}>{text.done}</Button>}
        </>
    );
};

/** The goal id of a tree goal's agenda key (`account-goal:<id>`); undefined for any other key. */
const accountGoalId = (key: string) => key.startsWith('account-goal:') ? key.slice('account-goal:'.length) : undefined;

const AgendaRow = withViewModel<AgendaRowViewModel, { item: AgendaItem; now: Date; owner?: string; workspaceId: string; selection: BulkSelection }>(AgendaRowViewModel, ({ viewModel: runner, props: { item, now, owner, workspaceId, selection } }) => {
    const [remove] = RemoveCharacterTimer.use();
    const text = useTranslation(agendaText);
    const { common } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const limits = useEvidenceAgeLimits();
    const source: EvidenceSource | undefined = item.timer ? 'recordedTimer' : item.mail ? 'mailbox' : item.type === 'repair' ? 'characterSection' : undefined;
    const age = source ? assessEvidenceAge(item.evidenceAt, source, limits, now) : undefined;
    const displayState = age?.custom && age.stale ? 'stale'
        : age?.custom && item.state === 'stale' && !age.stale && (!item.mail || !item.at || item.at > now) ? 'unknown' : item.state;
    const details = [agendaDetail(item, now, text, locale), ...(age ? evidenceAgeMarkers(age, locale) : [])].join(' · ');
    const goalId = item.type === 'accountGoal' ? accountGoalId(item.key) : undefined;

    return (
        <div className='agenda-inline agenda-item-row'>
            {/* Only reminders are the player's own rows here; timers, mail and goals are observed or edited elsewhere. */}
            {item.reminder && (
                <Checkbox disabled={runner.busy} checked={selection.has(item.reminder.id.toString())}
                    onChange={() => selection.toggle(item.reminder!.id.toString())}
                    aria-label={fillTemplate(text.bulk.select, { name: item.title })} />
            )}
            <Tag severity={stateColors[displayState]} value={displayState === item.state && item.stateLabel ? item.stateLabel : text.states[displayState]} />
            <div className='agenda-row-body'>
                <p className='agenda-text'>
                    {owner && <>{owner}{item.characterId && <EntityCardTrigger entity={{ kind: 'character', id: item.characterId }} name={owner} />}{' · '}</>}
                    {item.title}
                    {item.timer && <EntityCardTrigger entity={{ kind: 'timer', id: item.timer.id.toString(), characterId: item.timer.characterId.toString() }} name={item.title} />}
                    {goalId && <EntityCardTrigger entity={{ kind: 'goal', id: goalId }} name={item.title} />}
                </p>
                <div className='agenda-caption agenda-secondary'>
                    {details}
                </div>
            </div>
            {item.timer && !item.timer.isProfessionRecord && item.timer.source !== TimerSource.observed && <Button size='small' variant='ghost' disabled={runner.busy} onClick={() => runner.removeTimer(remove, item.timer!.id, common.saveFailed)}>{text.row.remove}</Button>}
            {item.reminder && <ReminderActions reminder={item.reminder} runner={runner} />}
            {item.type === 'goldGoal' && <AtlasLinkButton size='small' variant='ghost' to='/ledger'>{text.row.openGoldGoals}</AtlasLinkButton>}
            {item.type === 'accountGoal' && <AtlasLinkButton size='small' variant='ghost' to={`/goals?workspace=${workspaceId}`}>{text.row.openAccountGoals}</AtlasLinkButton>}
            {runner.error && <div role='alert' className='agenda-full'><Message severity='error' text={runner.error} live={false} /></div>}
        </div>
    );
});

const Agenda = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const id = Guid.parse(workspaceId);
    const [directory] = CharactersInWorkspace.use({ workspaceId: id });
    const [trees] = GoalTreeInWorkspace.use({ workspaceId: id });
    const { state: goalStates } = useTranslation(goalTreeText);
    const calendarText = useTranslation(agendaCalendarText);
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
            <div role='alert'><Message severity='info' text={page.timersNote} live={false} /></div>
            <AtlasLink to='/agenda/week' className='agenda-start'>{page.weekLink}</AtlasLink>
            {!isDemo && <AtlasLink to={`/agenda/week#${agendaCalendarAnchor}`} className='agenda-start'>{calendarText.title}</AtlasLink>}
            <AtlasLink to={`${dungeonPartyPath}?workspace=${workspaceId}`} className='agenda-start'>{dungeonPartyTitle}</AtlasLink>
            <AtlasLink to={`/agenda/repeatables?workspace=${workspaceId}`} className='agenda-start'>{repeatables.title}</AtlasLink>
            <Surface as='section' aria-labelledby='agenda-list-title' className='agenda-panel agenda-stack agenda-stack--tight'>
                <div className='agenda-inline agenda-inline--wide'>
                    <h2 id='agenda-list-title' className='agenda-heading agenda-grow'>{page.listTitle}</h2>
                    <ToggleGroup value={grouping} onChange={value => setGrouping(value as 'time' | 'character')} aria-label={page.groupBy}
                        options={[{ value: 'time', label: page.byTime }, { value: 'character', label: page.byCharacter }]} />
                </div>
                <CharacterFilterSelect characters={characters} filter={filter} />
                <ReminderBulkEdit workspaceId={id} reminders={shownReminders} selection={selection} characters={characters} />
                {!trees.isAuthorized && <div role='alert'><Message severity='warn' text={page.accountGoalsUnauthorized} live={false} /></div>}
                {trees.isAuthorized && !trees.isSuccess && !trees.isPerforming && <div role='alert'><Message severity='error' text={page.accountGoalsFailed} live={false} /></div>}
                {!equipment.isAuthorized && <div role='alert'><Message severity='warn' text={page.equipmentUnauthorized} live={false} /></div>}
                {equipment.isAuthorized && !equipment.isSuccess && !equipment.isPerforming && <div role='alert'><Message severity='error' text={page.equipmentFailed} live={false} /></div>}
                {!tradeWindows.isAuthorized && <div role='alert'><Message severity='warn' text={page.tradeWindowsUnauthorized} live={false} /></div>}
                {tradeWindows.isAuthorized && !tradeWindows.isSuccess && !tradeWindows.isPerforming && <div role='alert'><Message severity='error' text={page.tradeWindowsFailed} live={false} /></div>}
                <QueryState
                    isReady={timers.isReady && reminders.isReady}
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
                        <section key={group.key} aria-label={group.title} className='agenda-day'>
                            <h3 className='agenda-heading agenda-heading--minor agenda-secondary'>{group.title}</h3>
                            {group.items.map(item => <AgendaRow
                                key={item.key} item={item} now={now} workspaceId={workspaceId} selection={selection}
                                owner={grouping === 'time' ? agendaOwner(item, characters) : undefined} />)}
                        </section>
                    ))}
                </QueryState>
            </Surface>
            <Surface as='section' aria-labelledby='agenda-add-title' className='agenda-panel agenda-stack'>
                <h2 id='agenda-add-title' className='agenda-heading'>{page.addTitle}</h2>
                {characters.options.length === 0
                    ? <p className='agenda-text agenda-secondary'>{page.noCharacters}</p>
                    : <SetTimerForm workspaceId={workspaceId} characters={characters} />}
                <CreateReminderForm workspaceId={workspaceId} characters={characters} />
            </Surface>
            {!isDemo && <PrepWindowsPanel workspaceId={id} now={now} />}
            {!isDemo && (hasDirectLoopbackSession() || hasHostCodeSession()) && <>
                <LentAndOwedPanel workspaceId={id} now={now} />
                <RunRosterPanel key={String(id)} workspaceId={id} now={now} />
            </>}
            <AgendaDownload workspaceId={workspaceId} />
            <RaidPrepDownload workspaceId={workspaceId} />
            <AtlasLink to='/settings#browser-notifications' className='agenda-start'>{page.notificationSettings}</AtlasLink>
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
        <section className='agenda-stack agenda-stack--loose'>
            <h1 className='agenda-title'>{page.title}</h1>
            {selected
                ? <Agenda key={selected.id.toString()} workspaceId={selected.id.toString()} isDemo={selected.isDemo} />
                : <p className='agenda-text agenda-secondary'>{isLoading ? page.loading : page.noWorkspace}</p>}
        </section>
    );
};
