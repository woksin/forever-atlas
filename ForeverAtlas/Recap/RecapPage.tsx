// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useCallback, useId, useState } from 'react';
import { Alert, Box, Button, Paper, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ImportHistory } from '../Accounts/Import/History/History';
import { useNow } from '../Agenda/useNow';
import { dateInZone, isValidZone } from '../Agenda/Week/weekItems';
import { CharacterDirectoryEntry, CharactersInWorkspace } from '../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../Design/AccessibilityContext';
import { SessionsInWorkspace } from '../Farming/Sessions/Journal/Journal';
import { RealizedLedgerInPeriod } from '../Ledger/Statement/Period/Period';
import { AlertsInWorkspace } from '../Notifications/AlertHistory/Listing/Listing';
import { ProfessionRecordsInWorkspace } from '../Professions/Matrix/Records/Records';
import { PlayedTimeInWorkspace } from '../Progression/Leveling/PlayedTime/PlayedTime';
import { useSelectedWorkspace } from '../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { JourneyRead, JourneyReadResult } from './JourneyRead';
import { alertsBlock, cooldownBlock, farmBlock, goldBlock, importsBlock, journeyBlocks, ledgerBlock, noData, playedTimeBlock, RecapBlock, unavailable } from './recapBlocks';
import { recapMarkdown } from './recapMarkdown';
import { containsInstant, recapPeriod, RecapPeriod } from './recapPeriod';

type ReadStatus = RecapBlock['status'];

const readStatus = (read: { isReady: boolean; isSuccess: boolean; isAuthorized: boolean }): ReadStatus =>
    !read.isAuthorized || !read.isSuccess ? 'unavailable' : !read.isReady ? 'loading' : undefined;

const RecapSection = ({ block }: { block: RecapBlock }) => {
    const heading = useId();
    return (
        <Paper variant='outlined' component='section' aria-labelledby={heading} sx={{ p: 2, display: 'grid', gap: 1, overflowWrap: 'anywhere' }}>
            <Typography id={heading} variant='h2' component='h2'>{block.title}</Typography>
            <Typography variant='body2' color='text.secondary'>Source: {block.source}</Typography>
            {block.status === 'loading' && <Typography role='status' color='text.secondary'>Loading…</Typography>}
            {block.status === 'unavailable' && <Typography color='error'>{unavailable}</Typography>}
            {!block.status && <>
                {block.empty && <Typography color='text.secondary'>{noData}</Typography>}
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
    const copy = async () => {
        setIsCopying(true);
        setMessage('');
        try {
            await navigator.clipboard.writeText(recapMarkdown(period, isDemo, blocks));
            setMessage('Recap copied as Markdown.');
        } catch {
            setMessage('Could not copy the recap. Check your browser’s clipboard permissions.');
        } finally {
            setIsCopying(false);
        }
    };
    return (
        <Box sx={{ display: 'flex', flexWrap: 'wrap', alignItems: 'center', gap: 1 }}>
            <Button variant='outlined' disabled={isCopying || blocks.some(block => block.status === 'loading')} onClick={copy}>Copy Markdown</Button>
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
        ? result.moments.map(moment => ({ name: character.name, moment })) : []);
    return { report, status, moments };
};

const formatInZone = (timeZone: string, timeFormat: 'system' | 'hour12' | 'hour24') => {
    const dateTime = new Intl.DateTimeFormat(undefined, {
        dateStyle: 'medium', timeStyle: 'short', timeZone,
        hour12: timeFormat === 'system' ? undefined : timeFormat === 'hour12',
    });
    return (date: Date) => dateTime.format(new Date(date));
};

type ContentProps = { workspaceId: Guid; period: RecapPeriod; now: Date; isDemo: boolean };

const RecapContent = ({ workspaceId, period, now, isDemo }: ContentProps) => {
    const [ledger] = RealizedLedgerInPeriod.use({ workspaceId, startDate: period.start, endDate: period.end, timeZoneId: period.timeZone });
    const [sessions] = SessionsInWorkspace.use({ workspaceId });
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const [cooldowns] = ProfessionRecordsInWorkspace.use({ workspaceId });
    const [imports] = ImportHistory.use({ workspaceId });
    const [alerts] = AlertsInWorkspace.use({ workspaceId });
    const [played] = PlayedTimeInWorkspace.use({ workspaceId });
    const { preferences } = useAccessibility();
    const directoryStatus = readStatus(directory);
    const characters = directoryStatus ? [] : directory.data;
    const timelines = useTimelines(characters);
    const names = new Map(characters.map(character => [character.id.toString(), character.name]));
    const nameOf = (id: Guid | null | undefined) => id ? names.get(id.toString()) ?? 'Unknown character' : 'Account';
    const inPeriod = containsInstant(period, now);
    const formatAt = formatInZone(period.timeZone, preferences.timeFormat);
    const moments = timelines.moments.filter(({ moment }) => inPeriod(moment.occurredAt));
    const journey = journeyBlocks(moments, formatAt).map(block => ({ ...block, status: directoryStatus ?? timelines.status }));

    const blocks: RecapBlock[] = [
        { ...ledgerBlock(ledger.data), status: readStatus(ledger) },
        { ...farmBlock(sessions.data, inPeriod, formatAt, nameOf), status: readStatus(sessions) },
        ...journey,
        { ...goldBlock(characters, period, inPeriod, formatAt), status: directoryStatus },
        { ...playedTimeBlock(played.data?.characters ?? [], period, inPeriod, formatAt), status: readStatus(played) },
        { ...alertsBlock(alerts.data ?? [], inPeriod, formatAt), status: readStatus(alerts) },
        { ...cooldownBlock(cooldowns.data, inPeriod, formatAt, nameOf), status: readStatus(cooldowns) },
        { ...importsBlock(imports.data, inPeriod, formatAt), status: readStatus(imports) },
    ];
    return (
        <>
            {characters.map(character => <JourneyRead key={character.id.toString()} id={character.id} report={timelines.report} />)}
            <CopyRecap key={`${period.start}/${period.end}/${period.timeZone}`} period={period} isDemo={isDemo} blocks={blocks} />
            {blocks.map(block => <RecapSection key={block.title} block={block} />)}
        </>
    );
};

const RecapFilters = ({ workspaceId, isDemo }: { workspaceId: Guid; isDemo: boolean }) => {
    const now = useNow();
    const [picked, setPicked] = useState('');
    const [timeZone, setTimeZone] = useState(() => Intl.DateTimeFormat().resolvedOptions().timeZone);
    const zoneOk = isValidZone(timeZone);
    const today = zoneOk ? dateInZone(now, timeZone) : '';
    const period = zoneOk ? recapPeriod(picked, today, timeZone) : undefined;
    const invalidDate = zoneOk && !period;
    return (
        <>
            <Typography>Look back at records already in Forever Atlas. Choose a date to see its Monday–Sunday ISO week. The default includes today and the previous six dates. Nothing after now is included.</Typography>
            {isDemo && <Alert severity='info'>Demo workspace — not live game data.</Alert>}
            <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 2, alignItems: 'flex-start' }}>
                <TextField label='Date in ISO week' type='date' size='small' value={picked} onChange={event => setPicked(event.target.value)}
                    error={invalidDate} helperText={invalidDate ? 'Choose a valid date no later than today.' : 'Leave blank for the last 7 days.'}
                    slotProps={{ inputLabel: { shrink: true }, htmlInput: { max: today } }} />
                <TextField label='Time zone' size='small' value={timeZone} onChange={event => setTimeZone(event.target.value.trim())}
                    error={!zoneOk} helperText={zoneOk ? 'For example, Europe/Paris.' : 'Enter a recognized time zone, such as UTC or America/New_York.'} />
                {picked && <Button onClick={() => setPicked('')}>Use last 7 days</Button>}
            </Box>
            {period && <>
                <Typography role='status'>{period.label} · {period.start} through {period.end} · {period.timeZone}</Typography>
                <RecapContent workspaceId={workspaceId} period={period} now={now} isDemo={isDemo} />
            </>}
        </>
    );
};

export const RecapPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <Box component='section' sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
            <Typography variant='h1' component='h1'>Recap</Typography>
            {selected ? <RecapFilters key={selected.id.toString()} workspaceId={selected.id} isDemo={selected.isDemo} /> : (
                <Typography color='text.secondary'>{isLoading ? 'Loading…' : isFailed ? 'Could not load workspaces.' : 'No workspace yet.'}</Typography>
            )}
        </Box>
    );
};
