// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { ExportAudience, ExportNotice } from '../Exporting/ExportNotice';
import { useCallback, useId, useState } from 'react';
import { EmptyState } from '../Design/EmptyState';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Alert, Box, Button, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ImportHistory } from '../Accounts/Import/History/History';
import { useNow } from '../Agenda/useNow';
import { dateInZone, isValidZone } from '../Agenda/Week/weekItems';
import { CurrencyHistoryInWorkspace } from '../Characters/Roster/Currencies/History/History';
import { CharacterDirectoryEntry, CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../Design/AccessibilityContext';
import { GoldGoalsInWorkspace } from '../Goals/Gold/Progress/Progress';
import { GoalMilestonesInWorkspace } from '../Goals/Milestones/Listing/Listing';
import { GoalTreeInWorkspace } from '../Goals/Tree/Overview/Overview';
import { AuctionOutcomesInPeriod } from '../Market/Selling/Outcomes/Outcomes';
import { SessionsInWorkspace } from '../Farming/Sessions/Journal/Journal';
import { SentMailInWorkspace } from '../Inventory/OutgoingMail/Sent/Sent';
import { MailInTransitForWorkspace } from '../Inventory/OutgoingMail/Transit/Transit';
import { RealizedLedgerReview } from '../Ledger/Statement/Review/Review';
import { AlertsInWorkspace } from '../Notifications/AlertHistory/Listing/Listing';
import { ProfessionRecordsInWorkspace } from '../Professions/Matrix/Records/Records';
import { PlayedTimeInWorkspace } from '../Progression/Leveling/PlayedTime/PlayedTime';
import { PinnedJournalNote } from '../Characters/Journal/Listing/PinnedJournalNote';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { fillTemplate } from '../Localization/fillTemplate';
import { JourneyRead, JourneyReadResult } from './JourneyRead';
import { alertsBlock, auctionOutcomesBlock, cooldownBlock, currencyBlock, farmBlock, goalsBlock, goldBlock, importsBlock, journeyBlocks, ledgerBlock, mailInTransitBlock, playedTimeBlock, readStatus, sentMailBlock, withGdkpGoldContext, RecapBlock, RecapContext } from './recapBlocks';
import { recapHighlights } from './recapHighlights';
import { recapMarkdown } from './recapMarkdown';
import { containsInstant, formatInZone, recapPeriod, recapPreviousRange, RecapPeriod } from './recapPeriod';
import { useLedgerLabels } from '../Ledger/useLedgerLabels';
import { notificationsText } from '../Notifications/notificationsText';
import { recapText } from './recapText';
import { ScorecardPanel } from './Scorecard/ScorecardPanel';
import { panelPadding, stackedFormSx } from '../Design/responsive';
import { formatRange } from '../Design/evidence';
import { WeeklyReviewPanel } from './WeeklyReview/WeeklyReviewPanel';
import { weeklyReviewText } from './WeeklyReview/weeklyReviewText';

type ReadStatus = RecapBlock['status'];

const combinedStatus = (...reads: Parameters<typeof readStatus>[]): ReadStatus =>
    reads.some(read => readStatus(read) === 'unavailable') ? 'unavailable' : reads.some(read => readStatus(read) === 'loading') ? 'loading' : undefined;

const RecapSection = ({ block }: { block: RecapBlock }) => {
    const heading = useId();
    const { section } = useTranslation(recapText);
    return (
        <Paper variant='outlined' component='section' aria-labelledby={heading} sx={{ p: panelPadding, display: 'grid', gap: 1, overflowWrap: 'anywhere' }}>
            <Typography id={heading} variant='h2' component='h2'>{block.title}</Typography>
            <Typography variant='body2' color='text.secondary'>{fillTemplate(section.source, { source: block.source })}</Typography>
            {block.status === 'loading' && <Typography role='status' color='text.secondary'>{section.loading}</Typography>}
            {block.status === 'unavailable' && <Typography color='error'>{section.unavailable}</Typography>}
            {!block.status && <>
                {block.empty && <Typography color='text.secondary'>{section.noData}</Typography>}
                {block.summary && <Typography>{block.summary}</Typography>}
                {!!block.rows?.length && (
                    <Box component='ul' sx={{ m: 0, pl: 3 }}>
                        {block.rows.map((row, index) => <Typography key={index} component='li' variant='body2'>{row}</Typography>)}
                    </Box>
                )}
            </>}
            {block.note && <Typography variant='body2' color='text.secondary'>{block.note}</Typography>}
        </Paper>
    );
};

const CopyRecap = ({ period, isDemo, blocks }: { period: RecapPeriod; isDemo: boolean; blocks: RecapBlock[] }) => {
    const [message, setMessage] = useState('');
    const [isCopying, setIsCopying] = useState(false);
    const text = useTranslation(recapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const copy = async () => {
        setIsCopying(true);
        setMessage('');
        try {
            await navigator.clipboard.writeText(recapMarkdown(text, period, isDemo, blocks, locale));
            setMessage(text.copy.copied);
        } catch {
            setMessage(text.copy.failed);
        } finally {
            setIsCopying(false);
        }
    };
    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
            <ExportNotice audience={ExportAudience.Private} />
            <Button variant='outlined' disabled={isCopying || blocks.some(block => block.status === 'loading')} onClick={copy}>{text.copy.button}</Button>
            <Typography role='status' variant='body2'>{message}</Typography>
        </Box>
    );
};

const useTimelines = (characters: CharacterDirectoryEntry[]) => {
    const [timelines, setTimelines] = useState<Record<string, JourneyReadResult>>({});
    const report = useCallback((key: string, result: JourneyReadResult) => {
        setTimelines(previous => ({ ...previous, [key]: result }));
    }, []);
    const results = characters.map(character => ({ character, result: timelines[character.id.toString()] }));
    let status: ReadStatus;
    if (results.some(({ result }) => !result || result.status === 'loading')) status = 'loading';
    else if (results.some(({ result }) => result.status === 'unavailable')) status = 'unavailable';
    const moments = results.flatMap(({ character, result }) => result?.status === 'ready'
        ? result.moments.map(moment => ({ name: character.name, characterId: character.id.toString(), isDemo: character.isDemo, moment })) : []);
    return { report, status, moments };
};

type ContentProps = { workspaceId: Guid; period: RecapPeriod; now: Date; isDemo: boolean; copyOnly: boolean };

const RecapContent = ({ workspaceId, period, now, isDemo, copyOnly }: ContentProps) => {
    const [ledger] = RealizedLedgerReview.use({ workspaceId, startDate: period.start, endDate: period.end, timeZoneId: period.timeZone });
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const [cooldowns] = ProfessionRecordsInWorkspace.use({ workspaceId });
    const [imports] = ImportHistory.use({ workspaceId });
    const [alerts] = AlertsInWorkspace.use({ workspaceId });
    const [played] = PlayedTimeInWorkspace.use({ workspaceId });
    const [currencies] = CurrencyHistoryInWorkspace.use({ workspaceId });
    const [sentMail] = SentMailInWorkspace.use({ workspaceId });
    const [inTransit] = MailInTransitForWorkspace.use({ workspaceId });
    const [milestones] = GoalMilestonesInWorkspace.use({ workspaceId });
    const [treeGoals] = GoalTreeInWorkspace.use({ workspaceId });
    const [goldGoals] = GoldGoalsInWorkspace.use({ workspaceId });
    const [auctions] = AuctionOutcomesInPeriod.use({ workspaceId, startDate: period.start, endDate: period.end, timeZoneId: period.timeZone });
    const { preferences } = useAccessibility();
    const text = useTranslation(recapText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const { categoryLabels: ledgerCategories } = useLedgerLabels();
    const { categories: notificationCategories } = useTranslation(notificationsText);
    const context: RecapContext = { text, locale, ledgerCategories, notificationCategories };
    const directoryStatus = readStatus(directory);
    const characters = directoryStatus ? [] : directory.data;
    const timelines = useTimelines(characters);
    const names = new Map(characters.map(character => [character.id.toString(), character.name]));
    const nameOf = (id: Guid | null | undefined) => id ? names.get(id.toString()) ?? text.common.unknownCharacter : text.common.account;
    const inPeriod = containsInstant(period, now);
    const formatAt = formatInZone(locale, period.timeZone, preferences.timeFormat);
    const journeyStatus = directoryStatus ?? timelines.status;
    const journey = journeyBlocks(context, timelines.moments.filter(({ moment }) => inPeriod(moment.occurredAt)), formatAt)
        .map(block => ({ ...block, status: journeyStatus }));
    const playedCharacters = played.data?.characters ?? [];

    const blocks: RecapBlock[] = [
        ...recapHighlights(context, period, now, isDemo, {
            ledger: { data: ledger.data, status: readStatus(ledger) },
            sessions: { data: sessions.data, status: readStatus(sessions) },
            played: { data: playedCharacters, status: readStatus(played) },
            journey: { data: timelines.moments, status: journeyStatus },
        }),
        { ...ledgerBlock(context, ledger.data?.current), status: readStatus(ledger) },
        { ...farmBlock(context, sessions.data, inPeriod, formatAt, nameOf), status: readStatus(sessions) },
        ...journey,
        { ...withGdkpGoldContext(context, goldBlock(context, characters, period, inPeriod, formatAt), ledger.data?.current), status: directoryStatus },
        { ...playedTimeBlock(context, playedCharacters, period, inPeriod, formatAt), status: readStatus(played) },
        { ...currencyBlock(context, currencies.data, period, inPeriod, formatAt, nameOf), status: readStatus(currencies) },
        { ...sentMailBlock(context, sentMail.data, period, inPeriod, formatAt), status: readStatus(sentMail) },
        { ...mailInTransitBlock(context, inTransit.data, inPeriod, formatAt), status: readStatus(inTransit) },
        { ...goalsBlock(context, milestones.data, treeGoals.data[0]?.goals ?? [], goldGoals.data[0]?.goals ?? [], inPeriod, formatAt), status: combinedStatus(milestones, treeGoals, goldGoals) },
        { ...auctionOutcomesBlock(context, auctions.data), status: readStatus(auctions) },
        { ...alertsBlock(context, alerts.data ?? [], inPeriod, formatAt), status: readStatus(alerts) },
        { ...cooldownBlock(context, cooldowns.data, inPeriod, formatAt, nameOf), status: readStatus(cooldowns) },
        { ...importsBlock(context, imports.data, inPeriod, formatAt), status: readStatus(imports) },
    ];
    return (
        <>
            {characters.map(character => <JourneyRead key={character.id.toString()} id={character.id} report={timelines.report} />)}
            <CopyRecap key={`${period.start}/${period.end}/${period.timeZone}`} period={period} isDemo={isDemo} blocks={blocks} />
            {copyOnly
                ? blocks.some(block => block.status === 'loading') && <Typography role='status' color='text.secondary'>{text.section.loading}</Typography>
                : blocks.map(block => <RecapSection key={block.title} block={block} />)}
            {!copyOnly && <PinnedJournalNote workspaceId={workspaceId} characterName={id => names.get(id)} recap />}
            {!copyOnly && <ScorecardPanel workspaceId={workspaceId} timeZone={period.timeZone} />}
        </>
    );
};

export const RecapFilters = ({ workspaceId, isDemo, copyOnly = false }: { workspaceId: Guid; isDemo: boolean; copyOnly?: boolean }) => {
    const now = useNow();
    const { page, period: periodText } = useTranslation(recapText);
    const reviewText = useTranslation(weeklyReviewText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const [weekly, setWeekly] = useState(false);
    const [picked, setPicked] = useState('');
    const [timeZone, setTimeZone] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone);
    const zoneOk = isValidZone(timeZone);
    const today = zoneOk ? dateInZone(now, timeZone) : '';
    const period = zoneOk ? recapPeriod(periodText, picked || (weekly ? today : ''), today, timeZone) : undefined;
    const invalidDate = zoneOk && !period;
    const currentWeek = weekly && zoneOk ? recapPeriod(periodText, today, today, timeZone) : undefined;
    const previousWeek = currentWeek && recapPreviousRange(currentWeek);
    return (
        <>
            {isDemo && <Alert severity='info'>{page.demo}</Alert>}
            {!copyOnly && <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1 }}>
                <Button aria-pressed={!weekly} variant={!weekly ? 'contained' : 'outlined'} onClick={() => setWeekly(false)}>{reviewText.recap}</Button>
                <Button aria-pressed={weekly} variant={weekly ? 'contained' : 'outlined'} onClick={() => setWeekly(true)}>{reviewText.review}</Button>
            </Box>}
            {weekly && <Typography>{reviewText.intro}</Typography>}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'flex-start', ...stackedFormSx }}>
                <TextField autoFocus={copyOnly} label={weekly ? reviewText.date : page.dateLabel} type='date' size='small' value={picked || (weekly ? today : '')} onChange={event => setPicked(event.target.value)}
                    error={invalidDate} helperText={invalidDate ? page.dateInvalid : (weekly ? undefined : page.dateHint)}
                    slotProps={{ inputLabel: { shrink: true }, htmlInput: { max: today } }} />
                <TextField label={page.timeZoneLabel} size='small' value={timeZone} onChange={event => setTimeZone(event.target.value.trim())}
                    error={!zoneOk} helperText={zoneOk ? page.timeZoneHint : page.timeZoneInvalid} />
                {weekly && previousWeek && <>
                    <Button onClick={() => setPicked(today)}>{reviewText.currentWeek}</Button>
                    <Button onClick={() => setPicked(previousWeek.start)}>{reviewText.lastWeek}</Button>
                </>}
                {!weekly && picked && <Button onClick={() => setPicked('')}>{page.useLast7Days}</Button>}
            </Box>
            {period && <>
                <Typography role='status'>{fillTemplate(page.range, { label: period.label, range: formatRange(period.start, period.end, locale), timeZone: period.timeZone })}</Typography>
                {weekly ? <WeeklyReviewPanel key={`${period.start}/${period.timeZone}`} workspaceId={workspaceId} period={period} isDemo={isDemo}
                    canCarry={period.start === previousWeek?.start} />
                    : <RecapContent workspaceId={workspaceId} period={period} now={now} isDemo={isDemo} copyOnly={copyOnly} />}
            </>}
        </>
    );
};

export const RecapPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    const { page } = useTranslation(recapText);
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>{page.title}</Typography>
            {selected ? (
                <>
                    <Typography>{page.intro}</Typography>
                    <RecapFilters key={selected.id.toString()} workspaceId={selected.id} isDemo={selected.isDemo} />
                </>
            ) : (
                isLoading || isFailed ? <Typography color='text.secondary'>{isLoading ? page.loadingWorkspaces : page.workspacesFailed}</Typography> : <EmptyState reason='noImport' section='recap' message={page.noWorkspace} />
            )}
        </Box>
    );
};
