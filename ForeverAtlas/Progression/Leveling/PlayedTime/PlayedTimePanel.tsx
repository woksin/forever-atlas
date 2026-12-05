// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Chip, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { DemoChip, Panel, formatInstant } from '../../progressionShared';
import { LevelingText, levelingText } from '../levelingText';
import { CharacterPlayedTimeRow, LevelTimelineEntry, PlayedTimeInWorkspace } from './PlayedTime';
import { scrollTableSx } from '../../../Design/responsive';

type PlayedText = LevelingText['played'];

/** Played time as days, hours and minutes; unknown stays unknown. */
export const formatPlayed = (seconds: number | undefined | null, text: PlayedText): string => {
    if (seconds === undefined || seconds === null) return text.unknown;
    const days = Math.floor(seconds / 86400);
    const hours = Math.floor((seconds % 86400) / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    if (days > 0) return fillTemplate(text.days, { days, hours, minutes });
    return hours > 0 ? fillTemplate(text.hours, { hours, minutes }) : fillTemplate(text.minutes, { minutes });
};

const EstimateChip = ({ text }: { text: PlayedText }) => <Chip size='small' variant='outlined' color='warning' label={text.estimate} />;

const pace = (row: CharacterPlayedTimeRow, text: PlayedText, locale?: string) => {
    if (row.xpPerPlayedHour === undefined || row.xpPerPlayedHour === null) return text.unknown;
    return fillTemplate(text.pace, { xp: Math.round(row.xpPerPlayedHour).toLocaleString(locale) });
};

const levelTime = (entry: LevelTimelineEntry, row: CharacterPlayedTimeRow, text: PlayedText, locale?: string) => {
    if (entry.playedSeconds === undefined || entry.playedSeconds === null) return text.unknown;
    if (entry.isCurrent) {
        const soFar = fillTemplate(text.soFar, { time: formatPlayed(entry.playedSeconds, text) });
        return row.playedObservedAt ? fillTemplate(text.asOf, { time: soFar, when: formatInstant(row.playedObservedAt, undefined, locale) }) : soFar;
    }
    return formatPlayed(entry.playedSeconds, text);
};

const basis = (entry: LevelTimelineEntry, text: PlayedText) => {
    if (entry.playedSeconds === undefined || entry.playedSeconds === null) return text.noObservation;
    return entry.isEstimate ? text.betweenLevelUps : text.fromObservations;
};

const Timeline = ({ row }: { row: CharacterPlayedTimeRow }) => {
    const { played: text } = useTranslation(levelingText);
    const { locale } = useMessageFormat();
    return (
    <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1 }}>
        <Typography variant='subtitle1' component='h3'>{fillTemplate(text.timelineTitle, { name: String(row.name) })}</Typography>
        {row.timeline.length === 0
            ? <Typography color='text.secondary'>{text.noSnapshots}</Typography>
            : (
                <TableContainer>
                    <Table size='small' aria-label={fillTemplate(text.timelineLabel, { name: String(row.name) })} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                <TableCell>{text.level}</TableCell>
                                <TableCell>{text.reached}</TableCell>
                                <TableCell>{text.playedOnLevel}</TableCell>
                                <TableCell>{text.basis}</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {[...row.timeline].sort((a, b) => b.level - a.level).map(entry => (
                                <TableRow key={entry.level}>
                                    <TableCell component='th' scope='row'>{entry.level}{entry.isCurrent ? text.current : ''}</TableCell>
                                    <TableCell>{entry.reachedAt ? formatInstant(entry.reachedAt, undefined, locale) : text.notObserved}</TableCell>
                                    <TableCell>
                                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                            {levelTime(entry, row, text, locale)}
                                            {entry.isEstimate && entry.playedSeconds != null && <EstimateChip text={text} />}
                                        </Box>
                                    </TableCell>
                                    <TableCell>{basis(entry, text)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            )}
    </Box>
    );
};

/** Played time per character with the account total, and the level timeline of the selected character. */
export const PlayedTimePanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId?: Guid }) => {
    const { played: text } = useTranslation(levelingText);
    const { locale } = useMessageFormat();
    const [result] = PlayedTimeInWorkspace.use({ workspaceId });
    const data = result.data;
    const rows = data?.characters ?? [];
    const accounts = data?.accounts ?? [];
    const selected = rows.find(row => row.id.toString() === characterId?.toString());

    return (
        <Panel title={text.title}>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage={text.noCharacters}>
                <Typography variant='body2' color='text.secondary'>
                    {text.intro}
                </Typography>
                <Typography>
                    {text.total} <strong>{formatPlayed(data?.totalPlayedSeconds, text)}</strong>
                    {data && data.observedCharacters > 0 && fillTemplate(data.observedCharacters === 1 ? text.acrossOne : text.acrossMany, { count: data.observedCharacters })}
                    {data && data.unknownCharacters > 0 && `${fillTemplate(text.unknownCharacters, { count: data.unknownCharacters })}${data.observedCharacters > 0 ? text.lowerBound : ''}`}
                </Typography>
                {accounts.length > 1 && (
                    <Box component='ul' sx={{ m: 0, pl: 3 }} aria-label={text.perAccount}>
                        {accounts.map(account => (
                            <li key={String(account.accountAlias)}>
                                {fillTemplate(text.accountLine, { alias: String(account.accountAlias), time: formatPlayed(account.totalPlayedSeconds, text) })}
                                {account.unknownCharacters > 0 && fillTemplate(text.accountUnknown, { count: account.unknownCharacters })}
                            </li>
                        ))}
                    </Box>
                )}
                <TableContainer>
                    <Table size='small' aria-label={text.perCharacter} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                <TableCell>{text.character}</TableCell>
                                <TableCell>{text.level}</TableCell>
                                <TableCell>{text.totalPlayed}</TableCell>
                                <TableCell>{text.onCurrentLevel}</TableCell>
                                <TableCell>{text.playedObserved}</TableCell>
                                <TableCell>{text.lastLogin}</TableCell>
                                <TableCell>{text.xpPerHour}</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {rows.map(row => (
                                <TableRow key={row.id.toString()} selected={row === selected}>
                                    <TableCell component='th' scope='row'>
                                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                            {String(row.name)}<DemoChip isDemo={row.isDemo} />
                                        </Box>
                                    </TableCell>
                                    <TableCell>{row.level ?? text.unknown}</TableCell>
                                    <TableCell>{formatPlayed(row.totalPlayedSeconds, text)}</TableCell>
                                    <TableCell>
                                        {formatPlayed(row.levelPlayedSeconds, text)}
                                        {row.levelPlayedSeconds != null && row.playedAtLevel != null && row.playedAtLevel !== row.level && fillTemplate(text.atLevel, { level: row.playedAtLevel })}
                                    </TableCell>
                                    <TableCell>{row.playedObservedAt ? formatRelative(row.playedObservedAt) : text.never}</TableCell>
                                    <TableCell>{row.lastLoginAt ? formatRelative(row.lastLoginAt) : text.unknown}</TableCell>
                                    <TableCell>
                                        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center', flexWrap: 'wrap' }}>
                                            {pace(row, text, locale)}
                                            {row.paceIsEstimate && row.xpPerPlayedHour != null && <EstimateChip text={text} />}
                                        </Box>
                                        {row.xpPerPlayedHour != null && row.paceFrom && row.paceTo && (
                                            <Typography variant='caption' color='text.secondary' component='div'>
                                                {fillTemplate(text.range, { from: formatInstant(row.paceFrom, undefined, locale), to: formatInstant(row.paceTo, undefined, locale) })}
                                            </Typography>
                                        )}
                                    </TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
                <Typography variant='caption' color='text.secondary'>
                    {text.footnote}
                </Typography>
                {selected && <Timeline row={selected} />}
            </QueryState>
        </Panel>
    );
};
