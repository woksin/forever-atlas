// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { RoadmapRow } from './RoadmapRow';

const timestamp = (value?: Date) => {
    const time = value == null ? NaN : new Date(value).getTime();
    return Number.isFinite(time) ? time : undefined;
};

const range = (projectedFrom?: Date, projectedTo?: Date) => {
    const from = timestamp(projectedFrom);
    const to = timestamp(projectedTo);
    return from != null && to != null && from <= to ? { from, to } : undefined;
};

const dependentsOf = (rows: readonly RoadmapRow[]) => {
    const dependents = new Map(rows.map(row => [row.id, new Set<string>()]));
    for (const row of rows) {
        for (const prerequisite of row.dependsOn) dependents.get(prerequisite)?.add(row.id);
    }
    return dependents;
};

const prerequisiteOrder = (rows: readonly RoadmapRow[], dependents: ReadonlyMap<string, ReadonlySet<string>>) => {
    const byId = new Map(rows.map(row => [row.id, row]));
    const remaining = new Map(rows.map(row => [row.id, row.dependsOn.length]));
    const ready = rows.filter(row => row.dependsOn.length === 0);
    const ordered: RoadmapRow[] = [];
    while (ready.length) {
        const row = ready.pop()!;
        ordered.push(row);
        for (const id of dependents.get(row.id) ?? []) {
            const count = remaining.get(id)! - 1;
            remaining.set(id, count);
            if (count === 0) ready.push(byId.get(id)!);
        }
    }
    return ordered;
};

interface PathStep {
    id: string;
    length: number;
    latest: number;
    previous?: PathStep;
}

const compareIds = (left: string, right: string) => left < right ? -1 : left > right ? 1 : 0;

const comparePaths = (left: PathStep, right: PathStep) =>
    right.length - left.length || right.latest - left.latest || compareIds(left.id, right.id);

const bestPath = (ids: Iterable<string>, paths: ReadonlyMap<string, PathStep>) => {
    let best: PathStep | undefined;
    for (const id of ids) {
        const candidate = paths.get(id);
        if (candidate && (!best || comparePaths(candidate, best) < 0)) best = candidate;
    }
    return best;
};

const criticalPath = (ordered: readonly RoadmapRow[]) => {
    const paths = new Map<string, PathStep>();
    for (const row of ordered) {
        if (!row.range) continue;
        const previous = bestPath(row.dependsOn, paths);
        paths.set(row.id, { id: row.id, length: (previous?.length ?? 0) + 1, latest: row.range.to, previous });
    }
    const path: string[] = [];
    for (let step = bestPath(paths.keys(), paths); step; step = step.previous) path.push(step.id);
    return path.reverse();
};

const countDownstream = (ordered: readonly RoadmapRow[], dependents: ReadonlyMap<string, ReadonlySet<string>>) => {
    const downstream = new Map<string, Set<string>>();
    // Every direct dependent is already counted in reverse prerequisite order. A diamond counts its shared goal once.
    for (const row of [...ordered].reverse()) {
        const direct = [...(dependents.get(row.id) ?? [])];
        downstream.set(row.id, new Set([...direct, ...direct.flatMap(id => [...(downstream.get(id) ?? [])])]));
    }
    return [...downstream].map(([id, affected]) => ({ id, count: affected.size }));
};

const findBottleneck = (ordered: readonly RoadmapRow[], dependents: ReadonlyMap<string, ReadonlySet<string>>) =>
    countDownstream(ordered, dependents)
        .filter(goal => goal.count > 0)
        .sort((left, right) => right.count - left.count || compareIds(left.id, right.id))[0];

/** Longest estimated chain, then latest finish of its last goal, then smallest ID. Bottleneck ties use smallest ID. */
export const buildRoadmap = (goals: readonly {
    id: string;
    name: string;
    done: boolean;
    dependsOn: readonly string[];
    deadline?: Date;
    projectedFrom?: Date;
    projectedTo?: Date;
}[]) => {
    const open = goals.filter(goal => !goal.done);
    const ids = new Set(open.map(goal => goal.id));
    const rows: RoadmapRow[] = open.map(goal => ({
        id: goal.id,
        name: goal.name,
        dependsOn: [...new Set(goal.dependsOn.filter(id => ids.has(id)))],
        deadline: timestamp(goal.deadline),
        range: range(goal.projectedFrom, goal.projectedTo),
    })).sort((left, right) => (left.range?.to ?? Infinity) - (right.range?.to ?? Infinity));
    const dependents = dependentsOf(rows);
    const ordered = prerequisiteOrder(rows, dependents);
    const hasCycle = ordered.length !== rows.length;
    return {
        rows,
        hasCycle,
        criticalPath: hasCycle ? [] : criticalPath(ordered),
        bottleneck: hasCycle ? undefined : findBottleneck(ordered, dependents),
    };
};
