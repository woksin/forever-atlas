// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { Panel } from '../../progressionShared';
import { runClock } from '../runTimes';
import { DungeonSplitsInWorkspace, type DungeonSplitGroup, type DungeonSplitRun } from './Splits';
import { dungeonSplitsText } from './dungeonSplitsText';

export const DungeonSplitsPanel = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(dungeonSplitsText);
    const [result] = DungeonSplitsInWorkspace.use({ workspaceId });
    return (
        <Panel title={text.title}>
            <QueryState {...result} hasData={result.hasData} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
                <p className='progression-caption'>{text.evidence}</p>
                {result.data.map(group => <DungeonRunTables key={group.name ?? ''} group={group} />)}
            </QueryState>
        </Panel>
    );
};

const DungeonRunTables = ({ group }: { group: DungeonSplitGroup }) => {
    const text = useTranslation(dungeonSplitsText);
    const format = useMessageFormat();
    const name = group.name ?? text.unnamed;
    const runLabel = (run: DungeonSplitRun) => format.fill(text.runLabel, {
        character: String(run.characterName), time: format.instant(run.enteredAt),
    });
    const duration = (seconds: number | undefined) => seconds == null ? text.unknown : runClock(seconds);
    const delta = (seconds: number | undefined) => seconds != null && seconds > 0 ? `+${duration(seconds)}` : duration(seconds);
    const runKey = (run: DungeonSplitRun) => `${run.characterId}:${run.id}`;

    return (
        <section>
            <h3 className='progression-panel__title'>{name}</h3>
            <p className='progression-caption'>{format.fill(text.summary, {
                count: group.runs.length, best: duration(group.bestClearSeconds), median: duration(group.medianClearSeconds),
            })}</p>
            <NativeCardTable aria-label={format.fill(text.runsFor, { name })}>
                <thead>
                    <tr>
                        <th scope='col'>{text.run}</th>
                        <th scope='col'>{text.clear}</th>
                        <th scope='col'>{text.delta}</th>
                        <th scope='col'>{text.deaths}</th>
                    </tr>
                </thead>
                <tbody>
                    {group.runs.map(run => (
                        <tr key={runKey(run)}>
                            <th scope='row'>{runLabel(run)}</th>
                            <td>{run.clearSeconds == null ? text.incomplete : run.isBest
                                ? format.fill(text.best, { time: duration(run.clearSeconds) }) : duration(run.clearSeconds)}</td>
                            <td>{delta(run.deltaSeconds)}</td>
                            <td>{run.observedDeaths == null ? text.unknown : format.number(run.observedDeaths)}</td>
                        </tr>
                    ))}
                </tbody>
            </NativeCardTable>
            {group.runs.some(run => run.bossSplits.length > 0) && <details>
                <summary>{text.bossSplits}</summary>
                <NativeCardTable aria-label={format.fill(text.splitsFor, { name })}>
                    <thead>
                        <tr>
                            <th scope='col'>{text.run}</th>
                            <th scope='col'>{text.segment}</th>
                            <th scope='col'>{text.splitTime}</th>
                            <th scope='col'>{text.delta}</th>
                        </tr>
                    </thead>
                    <tbody>
                        {group.runs.flatMap(run => run.bossSplits.map(split => (
                            <tr key={`${runKey(run)}:${split.number}`}>
                                <th scope='row'>{runLabel(run)}</th>
                                <td>{format.fill(text.segmentLabel, { number: split.number, from: split.fromBoss ?? text.entry, to: split.toBoss })}</td>
                                <td>{duration(split.seconds)}</td>
                                <td>{delta(split.deltaSeconds)}</td>
                            </tr>
                        )))}
                    </tbody>
                </NativeCardTable>
            </details>}
        </section>
    );
};
