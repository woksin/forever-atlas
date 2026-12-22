// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Button } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { CharactersInWorkspace } from '../../../Characters/Roster/Directory';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { DemoChip, Panel } from '../../progressionShared';
import { PlayedTimeInWorkspace, type LevelTimelineEntry } from '../PlayedTime';
import { formatPlayed } from '../formatPlayed';
import { levelingText } from '../levelingText';
import { compareLevelSplits } from './levelSplits';
import { levelSplitsText } from './levelSplitsText';
import { knownRuleset } from './splitsFile';
import { SplitsShareDialog } from './SplitsShareDialog';
import { useFriendSplits } from './useFriendSplits';

interface Props { workspaceId: Guid; isDemo: boolean }

export const LevelSplitsPanel = ({ workspaceId, isDemo }: Props) => {
    const text = useTranslation(levelSplitsText);
    const { played } = useTranslation(levelingText);
    const [result] = PlayedTimeInWorkspace.use({ workspaceId });
    const [directory] = CharactersInWorkspace.when(!isDemo).use({ workspaceId });
    const [showExport, setShowExport] = useState(false);
    const { friends, importFile, remove, error, busy } = useFriendSplits(isDemo ? undefined : workspaceId.toString());

    const rows = result.isReady && result.isAuthorized && result.isSuccess && result.hasData ? result.data.characters : [];
    const roster = directory.isReady && directory.isAuthorized && directory.isSuccess ? directory.data : [];
    const metadata = new Map(roster.map(row => [row.id.toString(), row]));
    const sources = rows.filter(row => !row.isDemo && row.timeline.some(split => !split.isCurrent && split.playedSeconds != null))
        .map(({ id, name, timeline }) => ({ id, name, timeline, ruleset: metadata.get(id.toString())?.ruleset, class: metadata.get(id.toString())?.class }));
    const { columns, best, levels, total, friendColumns } = compareLevelSplits(rows, friends);
    const ownRulesets = new Set(columns.map(column => knownRuleset(metadata.get(column.id.toString())?.ruleset)).filter(rule => rule !== undefined));
    const columnCount = columns.length + friendColumns.length;

    const duration = (seconds: number | undefined) => {
        if (seconds == null) return played.unknown;
        const minutes = formatPlayed(seconds, played);
        const remainder = fillTemplate(text.seconds, { seconds: seconds % 60 });
        if (seconds < 60) return remainder;
        return seconds % 60 === 0 ? minutes : `${minutes} ${remainder}`;
    };

    const splitTime = (entry: LevelTimelineEntry | undefined) => {
        if (entry?.playedSeconds == null) return played.unknown;
        const elapsed = duration(entry.playedSeconds);
        const time = entry.isCurrent ? fillTemplate(played.soFar, { time: elapsed }) : elapsed;
        return entry.isEstimate ? <em>{fillTemplate(text.estimate, { time })}</em> : time;
    };

    const deltaTag = (delta: number | undefined) => {
        if (delta === undefined) return null;
        const time = duration(Math.abs(delta));
        if (delta === 0) return <Tag severity='success' value={fillTemplate(text.matchesBest, { time })} />;
        if (delta < 0) return <Tag severity='success' value={fillTemplate(text.sharing.faster, { time })} />;
        return <Tag severity='danger' value={fillTemplate(text.slower, { time })} />;
    };

    const sum = () => {
        switch (total.kind) {
            case 'unknown': return fillTemplate(text.unknownFrom, { level: total.level });
            case 'complete': return duration(total.seconds);
        }
    };

    return (
        <Panel title={text.title}>
            {!isDemo && <>
                <div className='progression-row'>
                    <Button size='small' variant='outline' label={text.sharing.export} disabled={sources.length === 0} onClick={() => setShowExport(true)} />
                    <label className='progression-row'>{text.sharing.import}
                        <input type='file' accept='.json,application/json' onChange={event => {
                            const file = event.currentTarget.files?.[0];
                            event.currentTarget.value = '';
                            if (file) void importFile(file);
                        }} />
                    </label>
                </div>
                {busy && <p role='status'>{text.sharing.reading}</p>}
                {error && <div role='alert'><Message severity='error' text={text.sharing[error]} live={false} /></div>}
                {showExport && <SplitsShareDialog sources={sources} onClose={() => setShowExport(false)} />}
            </>}
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={levels.length === 0} emptyMessage={text.noTimeline}>
                <p className='progression-caption'>{text.legend}</p>
                <NativeCardTable aria-label={text.title} layout='scroll'>
                    <thead>
                        <tr>
                            <th scope='col'>{text.level}</th>
                            <th scope='col'>{text.best}</th>
                            {columns.map(({ id, name, isDemo }) => (
                                <th key={id.toString()} scope='col'>
                                    <div className='progression-row'>{name}<DemoChip isDemo={isDemo} /></div>
                                </th>
                            ))}
                            {friendColumns.map(({ nickname, ruleset }, index) => (
                                <th key={`friend-${index}`} scope='col'>
                                    <div className='progression-row'><bdi>{nickname}</bdi><Tag value={text.sharing.friend} /></div>
                                    {ruleset && [...ownRulesets].some(own => own !== ruleset) && <div className='progression-caption'>{text.sharing.otherRuleset}</div>}
                                    <Button size='small' variant='outline' label={text.sharing.remove}
                                        aria-label={fillTemplate(text.sharing.removeFriend, { nickname })} disabled={busy} onClick={() => remove(index)} />
                                </th>
                            ))}
                        </tr>
                    </thead>
                    <tbody>
                        {levels.map(level => (
                            <tr key={level}>
                                <th scope='row'>{level}</th>
                                <td>{best.has(level) ? <Tag severity='warn' value={splitTime(best.get(level))} /> : played.unknown}</td>
                                {columns.map(({ id, entries, levelDeltas }) => (
                                    <td key={id.toString()}>
                                        <div className='progression-row'>{splitTime(entries.get(level))}{deltaTag(levelDeltas.get(level))}</div>
                                    </td>
                                ))}
                                {friendColumns.map(({ entries, levelDeltas }, index) => {
                                    const split = entries.get(level);
                                    const time = duration(split?.seconds);
                                    return <td key={`friend-${index}`}>
                                        <div className='progression-row'>
                                            {split?.estimated ? <em>{fillTemplate(text.estimate, { time })}</em> : time}
                                            {deltaTag(levelDeltas.get(level))}
                                        </div>
                                    </td>;
                                })}
                            </tr>
                        ))}
                    </tbody>
                    {columns.length > 0 && <tfoot>
                        <tr><th scope='row'>{text.sumOfBest}</th><td>{sum()}</td><td colSpan={columnCount} /></tr>
                        <tr>
                            <th scope='row'>{text.possibleSaving}</th><td />
                            {columns.map(({ id, saving }) => <td key={id.toString()}>{duration(saving)}</td>)}
                            {friendColumns.length > 0 && <td colSpan={friendColumns.length} />}
                        </tr>
                    </tfoot>}
                </NativeCardTable>
            </QueryState>
        </Panel>
    );
};
