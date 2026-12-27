// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Message, Tag } from '@cratis/components/Display';
import type { Guid } from '@cratis/fundamentals';
import { ChartAlternative } from '../../../Design/ChartAlternative';
import { QueryState } from '../../../Design/QueryState';
import { useBreakpointDown } from '../../../Design/useMediaQuery';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { GoalState, GoalTreeInWorkspace, type AccountGoalProgress } from '../Overview';
import { GoalPaceInWorkspace, type GoalPace } from '../Pace';
import { goalTreeText } from '../goalTreeText';
import { buildRoadmap } from './roadmap';
import { roadmapText } from './roadmapText';
import { RoadmapTimeline } from './RoadmapTimeline';

type Roadmap = ReturnType<typeof buildRoadmap>;

const roadmapTable = (roadmap: Roadmap, names: ReadonlyMap<string, string>, text: ReturnType<typeof roadmapText.forLocale>,
    format: ReturnType<typeof useMessageFormat>, date: (time: number) => string) => {
    const onPath = new Set(roadmap.criticalPath);
    return roadmap.rows.map(({ id, name, range, deadline, dependsOn }) => {
        let finish = text.unknownPace;
        if (range) {
            const from = date(range.from);
            const to = date(range.to);
            finish = from === to ? to : format.fill(text.range, { from, to });
        }
        const highlights = [onPath.has(id) ? text.critical : '', roadmap.bottleneck?.id === id ? text.bottleneck : ''].filter(Boolean).join(' · ');
        return [name, finish, deadline == null ? text.none : date(deadline), dependsOn.map(id => names.get(id)).join(', ') || text.none, highlights || text.none];
    });
};

const RoadmapContent = ({ roadmap, demo }: { roadmap: Roadmap; demo: boolean }) => {
    const text = useTranslation(roadmapText);
    const { page } = useTranslation(goalTreeText);
    const format = useMessageFormat();
    const isNarrow = useBreakpointDown('sm');
    const date = new Intl.DateTimeFormat(format.locale, { dateStyle: 'medium', timeZone: 'UTC' }).format;
    const { rows, criticalPath, bottleneck, hasCycle } = roadmap;
    const names = new Map(rows.map(row => [row.id, row.name]));

    return (
        <section aria-label={text.title} className='goals-column goals-column--gap-2'>
            {demo && <div><Tag severity='warn' value={page.demoData} /></div>}
            {hasCycle
                ? <Message severity='warn'>{text.cycle}</Message>
                : <p className='goals-body'>
                    {criticalPath.length > 0 ? format.fill(text.path, { goals: criticalPath.map(id => names.get(id)).join(' → ') }) : text.noPath}
                </p>}
            {bottleneck && <div className='goals-row'>
                <Tag severity='warn' value={text.bottleneck} />
                <span className='goals-body'>{format.fill(bottleneck.count === 1 ? text.bottleneckOne : text.bottleneckMany, {
                    goal: names.get(bottleneck.id) ?? '', count: bottleneck.count,
                })}</span>
            </div>}
            <ChartAlternative tableFirst={isNarrow} label={text.timeline} summary={text.summary} rows={roadmapTable(roadmap, names, text, format, date)}
                columns={[text.goal, text.knownPace, text.deadline, text.prerequisite, text.highlights]}>
                <RoadmapTimeline rows={rows} criticalPath={criticalPath} date={date} />
            </ChartAlternative>
        </section>
    );
};

const joinPace = (goals: readonly AccountGoalProgress[], pace: readonly GoalPace[]) => {
    const paceById = new Map(pace.map(row => [row.goalId.toString(), row]));
    return goals.map(goal => {
        const id = goal.goalId.toString();
        const estimate = paceById.get(id);
        return {
            id,
            name: goal.name,
            done: goal.state === GoalState.reached || goal.state === GoalState.markedDone,
            dependsOn: goal.dependsOn.map(dependency => dependency.toString()),
            deadline: goal.deadline,
            projectedFrom: estimate?.projectedFrom,
            projectedTo: estimate?.projectedTo,
        };
    });
};

export const RoadmapView = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(roadmapText);
    const [tree] = GoalTreeInWorkspace.use({ workspaceId });
    const [pace] = GoalPaceInWorkspace.use({ workspaceId });
    const overview = tree.data?.[0];
    const roadmap = buildRoadmap(joinPace(overview?.goals ?? [], pace.data ?? []));

    return (
        <QueryState isReady={tree.isReady && pace.isReady} isPerforming={tree.isPerforming || pace.isPerforming}
            isAuthorized={tree.isAuthorized && pace.isAuthorized} isSuccess={tree.isSuccess && pace.isSuccess}
            hasData={tree.hasData && pace.isReady} isEmpty={roadmap.rows.length === 0} emptyMessage={text.empty}>
            <RoadmapContent roadmap={roadmap} demo={overview?.containsDemoData ?? false} />
        </QueryState>
    );
};
