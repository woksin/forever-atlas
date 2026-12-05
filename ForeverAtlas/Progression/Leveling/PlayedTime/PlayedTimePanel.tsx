// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { DemoChip, Panel, formatInstant } from '../../progressionShared';
import { CharacterPlayedTimeRow, LevelTimelineEntry, PlayedTimeInWorkspace } from './PlayedTime';

const unknown = 'Unknown';

/** Played time as days, hours and minutes; unknown stays unknown. */
export const formatPlayed = (seconds: number | undefined | null): string => {
    if (seconds === undefined || seconds === null) return unknown;
    const days = Math.floor(seconds / 86400);
    const hours = Math.floor((seconds % 86400) / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    if (days > 0) return `${days}d ${hours}h ${minutes}m`;
    return hours > 0 ? `${hours}h ${minutes}m` : `${minutes}m`;
};

const EstimateChip = () => <Chip size='small' variant='outlined' color='warning' label='Estimate' />;

const pace = (row: CharacterPlayedTimeRow) => {
    if (row.xpPerPlayedHour === undefined || row.xpPerPlayedHour === null) return unknown;
    return `${Math.round(row.xpPerPlayedHour).toLocaleString()} XP/h`;
};

const levelTime = (entry: LevelTimelineEntry, row: CharacterPlayedTimeRow) => {
    if (entry.playedSeconds === undefined || entry.playedSeconds === null) return unknown;
    if (entry.isCurrent) return `${formatPlayed(entry.playedSeconds)} so far${row.playedObservedAt ? ` (as of ${formatInstant(row.playedObservedAt)})` : ''}`;
    return formatPlayed(entry.playedSeconds);
};

const basis = (entry: LevelTimelineEntry) => {
    if (entry.playedSeconds === undefined || entry.playedSeconds === null) return 'No /played observation on this level and the next';
    return entry.isEstimate ? 'Time online between the two observed level-ups' : 'From /played observations';
};

const Timeline = ({ row }: { row: CharacterPlayedTimeRow }) => (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
        <Typography variant='subtitle1' component='h3'>Level timeline — {String(row.name)}</Typography>
        {row.timeline.length === 0
            ? <Typography color='text.secondary'>No level snapshots for this character yet. The addon records them at login, logout and level-up.</Typography>
            : (
                <TableContainer>
                    <Table size='small' aria-label={`Level timeline of ${String(row.name)}`}>
                        <TableHead>
                            <TableRow>
                                <TableCell>Level</TableCell>
                                <TableCell>Reached</TableCell>
                                <TableCell>Played on level</TableCell>
                                <TableCell>Basis</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {[...row.timeline].sort((a, b) => b.level - a.level).map(entry => (
                                <TableRow key={entry.level}>
                                    <TableCell>{entry.level}{entry.isCurrent ? ' (current)' : ''}</TableCell>
                                    <TableCell>{entry.reachedAt ? formatInstant(entry.reachedAt) : 'Not observed'}</TableCell>
                                    <TableCell>
                                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                            {levelTime(entry, row)}
                                            {entry.isEstimate && entry.playedSeconds != null && <EstimateChip />}
                                        </Box>
                                    </TableCell>
                                    <TableCell>{basis(entry)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
    </Box>
);

/** Played time per character with the account total, and the level timeline of the selected character. */
export const PlayedTimePanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId?: Guid }) => {
    const [result] = PlayedTimeInWorkspace.use({ workspaceId });
    const data = result.data;
    const rows = data?.characters ?? [];
    const accounts = data?.accounts ?? [];
    const selected = rows.find(row => row.id.toString() === characterId?.toString());

    return (
        <Panel title='Time played & pace'>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage='No characters yet.'>
                <Typography variant='body2' color='text.secondary'>
                    Played time is known only when the game reports it: type /played, or turn on the once-per-login request in the addon settings.
                    A total is as of its observation and is not advanced afterwards.
                </Typography>
                <Typography>
                    Total /played: <strong>{formatPlayed(data?.totalPlayedSeconds)}</strong>
                    {data && data.observedCharacters > 0 && ` across ${data.observedCharacters} ${data.observedCharacters === 1 ? 'character' : 'characters'}`}
                    {data && data.unknownCharacters > 0 && ` · ${data.unknownCharacters} unknown${data.observedCharacters > 0 ? ', so this is a lower bound' : ''}`}
                </Typography>
                {accounts.length > 1 && (
                    <Box component='ul' sx={{ m: 0, pl: 3 }} aria-label='Total played per account'>
                        {accounts.map(account => (
                            <li key={String(account.accountAlias)}>
                                {String(account.accountAlias)}: {formatPlayed(account.totalPlayedSeconds)}
                                {account.unknownCharacters > 0 && ` (${account.unknownCharacters} unknown)`}
                            </li>
                        ))}
                    </Box>
                )}
                <TableContainer>
                    <Table size='small' aria-label='Played time per character'>
                        <TableHead>
                            <TableRow>
                                <TableCell>Character</TableCell>
                                <TableCell>Level</TableCell>
                                <TableCell>Total /played</TableCell>
                                <TableCell>On current level</TableCell>
                                <TableCell>/played observed</TableCell>
                                <TableCell>Last observed login</TableCell>
                                <TableCell>XP per played hour</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {rows.map(row => (
                                <TableRow key={row.id.toString()} selected={row === selected}>
                                    <TableCell>
                                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                            {String(row.name)}<DemoChip isDemo={row.isDemo} />
                                        </Box>
                                    </TableCell>
                                    <TableCell>{row.level ?? unknown}</TableCell>
                                    <TableCell>{formatPlayed(row.totalPlayedSeconds)}</TableCell>
                                    <TableCell>
                                        {formatPlayed(row.levelPlayedSeconds)}
                                        {row.levelPlayedSeconds != null && row.playedAtLevel != null && row.playedAtLevel !== row.level && ` (at level ${row.playedAtLevel})`}
                                    </TableCell>
                                    <TableCell>{row.playedObservedAt ? formatRelative(row.playedObservedAt) : 'Never'}</TableCell>
                                    <TableCell>{row.lastLoginAt ? formatRelative(row.lastLoginAt) : unknown}</TableCell>
                                    <TableCell>
                                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                            {pace(row)}
                                            {row.paceIsEstimate && row.xpPerPlayedHour != null && <EstimateChip />}
                                        </Box>
                                        {row.xpPerPlayedHour != null && row.paceFrom && row.paceTo && (
                                            <Typography variant='caption' color='text.secondary' component='div'>
                                                {formatInstant(row.paceFrom)} – {formatInstant(row.paceTo)}
                                            </Typography>
                                        )}
                                    </TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
                <Typography variant='caption' color='text.secondary'>
                    XP per played hour spans the first and last retained observation. With two /played observations it uses their difference;
                    otherwise it is an estimate from the time between observed logins and the last snapshot of each session, which misses time after a session&apos;s last snapshot.
                    Last observed login is the newest login the addon recorded and Atlas imported, not necessarily the latest login.
                </Typography>
                {selected && <Timeline row={selected} />}
            </QueryState>
        </Panel>
    );
};
