// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { DemoChip, Panel } from '../../progressionShared';
import { PlayedTimeInWorkspace, type LevelTimelineEntry } from '../PlayedTime';
import { formatPlayed } from '../formatPlayed';
import { levelingText } from '../levelingText';
import { compareLevelSplits } from './levelSplits';
import { levelSplitsText } from './levelSplitsText';

export const LevelSplitsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(levelSplitsText);
    const { played } = useTranslation(levelingText);
    const [result] = PlayedTimeInWorkspace.use({ workspaceId });
    const { columns, best, levels, total } = compareLevelSplits(result.isReady && result.hasData ? result.data.characters : []);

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
        const time = duration(delta);
        return delta === 0
            ? <Tag severity='success' value={fillTemplate(text.matchesBest, { time })} />
            : <Tag severity='danger' value={fillTemplate(text.slower, { time })} />;
    };

    const sum = () => {
        switch (total.kind) {
            case 'unknown': return fillTemplate(text.unknownFrom, { level: total.level });
            case 'complete': return duration(total.seconds);
        }
    };

    return (
        <Panel title={text.title}>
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
                            </tr>
                        ))}
                    </tbody>
                    <tfoot>
                        <tr><th scope='row'>{text.sumOfBest}</th><td>{sum()}</td><td colSpan={columns.length} /></tr>
                        <tr>
                            <th scope='row'>{text.possibleSaving}</th><td />
                            {columns.map(({ id, saving }) => <td key={id.toString()}>{duration(saving)}</td>)}
                        </tr>
                    </tfoot>
                </NativeCardTable>
            </QueryState>
        </Panel>
    );
};
