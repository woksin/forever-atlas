// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { QueryState } from '../../../Design/QueryState';
import { formatRange } from '../../../Design/evidence';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { FoldedPanel } from '../../../Design/Planning';
import { DemoChip, formatInstant } from '../../progressionShared';
import { formatPlayed } from '../formatPlayed';
import { LevelingText, levelingText } from '../levelingText';
import { CharacterPlayedTimeRow, LevelTimelineEntry, PlayedTimeInWorkspace } from './PlayedTime';
import { NativeCardTable } from '../../../Design/NativeCardTable';

export { formatPlayed } from '../formatPlayed';

type PlayedText = LevelingText['played'];

const EstimateChip = ({ text }: { text: PlayedText }) => <Tag severity='warn' value={text.estimate} />;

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
    <div className='progression-stack progression-stack--compact'>
        <h3 className='progression-subheading'>{fillTemplate(text.timelineTitle, { name: String(row.name) })}</h3>
        {row.timeline.length === 0
            ? <p className='progression-text progression-muted'>{text.noSnapshots}</p>
            : (
                <NativeCardTable aria-label={fillTemplate(text.timelineLabel, { name: String(row.name) })} layout='scroll'>
                    <thead>
                        <tr>
                            <th scope='col'>{text.level}</th>
                            <th scope='col'>{text.reached}</th>
                            <th scope='col'>{text.playedOnLevel}</th>
                            <th scope='col'>{text.basis}</th>
                        </tr>
                    </thead>
                    <tbody>
                        {[...row.timeline].sort((a, b) => b.level - a.level).map(entry => (
                            <tr key={entry.level}>
                                <th scope='row'>{entry.level}{entry.isCurrent ? text.current : ''}</th>
                                <td>{entry.reachedAt ? formatInstant(entry.reachedAt, undefined, locale) : text.notObserved}</td>
                                <td>
                                    <div className='progression-row'>
                                        {levelTime(entry, row, text, locale)}
                                        {entry.isEstimate && entry.playedSeconds != null && <EstimateChip text={text} />}
                                    </div>
                                </td>
                                <td>{basis(entry, text)}</td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
            )}
    </div>
    );
};

/** Played time per character with the account total, and the level timeline of the selected character. */
export const PlayedTimePanel = ({ workspaceId, characterId }: { workspaceId: Guid; characterId?: Guid }) => {
    const { played: text } = useTranslation(levelingText);
    const { locale } = useMessageFormat();
    const [result] = PlayedTimeInWorkspace.use({ workspaceId });
    const data = result.isReady && result.hasData ? result.data : undefined;
    const rows = data?.characters ?? [];
    const accounts = data?.accounts ?? [];
    const selected = rows.find(row => row.id.toString() === characterId?.toString());

    return (
        <FoldedPanel title={text.title}>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage={text.noCharacters}>
                <p className='progression-text progression-text--small progression-muted'>
                    {text.intro}
                </p>
                <p className='progression-text'>
                    {text.total} <strong>{formatPlayed(data?.totalPlayedSeconds, text)}</strong>
                    {data && data.observedCharacters > 0 && fillTemplate(data.observedCharacters === 1 ? text.acrossOne : text.acrossMany, { count: data.observedCharacters })}
                    {data && data.unknownCharacters > 0 && `${fillTemplate(text.unknownCharacters, { count: data.unknownCharacters })}${data.observedCharacters > 0 ? text.lowerBound : ''}`}
                </p>
                {accounts.length > 1 && (
                    <ul className='progression-list' aria-label={text.perAccount}>
                        {accounts.map(account => (
                            <li key={String(account.accountAlias)}>
                                {fillTemplate(text.accountLine, { alias: String(account.accountAlias), time: formatPlayed(account.totalPlayedSeconds, text) })}
                                {account.unknownCharacters > 0 && fillTemplate(text.accountUnknown, { count: account.unknownCharacters })}
                            </li>
                        ))}
                    </ul>
                )}
                <NativeCardTable aria-label={text.perCharacter} layout='scroll'>
                    <thead>
                        <tr>
                            <th scope='col'>{text.character}</th>
                            <th scope='col'>{text.level}</th>
                            <th scope='col'>{text.totalPlayed}</th>
                            <th scope='col'>{text.onCurrentLevel}</th>
                            <th scope='col'>{text.playedObserved}</th>
                            <th scope='col'>{text.lastLogin}</th>
                            <th scope='col'>{text.xpPerHour}</th>
                        </tr>
                    </thead>
                    <tbody>
                        {rows.map(row => (
                            <tr key={row.id.toString()} className={row === selected ? 'progression-table-row--selected' : undefined}>
                                <th scope='row'>
                                    <div className='progression-row'>
                                        {String(row.name)}<DemoChip isDemo={row.isDemo} />
                                    </div>
                                </th>
                                <td>{row.level ?? text.unknown}</td>
                                <td>{formatPlayed(row.totalPlayedSeconds, text)}</td>
                                <td>
                                    {formatPlayed(row.levelPlayedSeconds, text)}
                                    {row.levelPlayedSeconds != null && row.playedAtLevel != null && row.playedAtLevel !== row.level && fillTemplate(text.atLevel, { level: row.playedAtLevel })}
                                </td>
                                <td>{row.playedObservedAt ? formatRelative(row.playedObservedAt, undefined, locale) : text.never}</td>
                                <td>{row.lastLoginAt ? formatRelative(row.lastLoginAt, undefined, locale) : text.unknown}</td>
                                <td>
                                    <div className='progression-row'>
                                        {pace(row, text, locale)}
                                        {row.paceIsEstimate && row.xpPerPlayedHour != null && <EstimateChip text={text} />}
                                    </div>
                                    {row.xpPerPlayedHour != null && row.paceFrom && row.paceTo && (
                                        <div className='progression-caption'>
                                            {formatRange(formatInstant(row.paceFrom, undefined, locale), formatInstant(row.paceTo, undefined, locale), locale)}
                                        </div>
                                    )}
                                </td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
                <span className='progression-caption progression-caption--block'>
                    {text.footnote}
                </span>
                {selected && <Timeline row={selected} />}
            </QueryState>
        </FoldedPanel>
    );
};
