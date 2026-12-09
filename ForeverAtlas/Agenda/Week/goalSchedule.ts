// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { QuietHours } from './weekPlan.ts';
import { maximumBlockMinutes, minimumBlockMinutes } from './weekPlan.ts';

/** The week block source of a block added from the goal schedule proposal (ADR 0262). Its source id is the goal. */
export const goalScheduleSource = 'goal-schedule';

/** Proposed blocks start and end on this grid of minutes. */
export const scheduleGrid = 5;
export const minutesPerDay = 1440;
export const minimumWindowMinutes = 15;
export const maximumWindowsPerWeekday = 4;

/** A time the player says they can usually play: a weekday (Sunday is 0) and a wall-clock span that ends the same day. */
export interface WeeklyWindow {
    weekday: number;
    startMinute: number;
    minutes: number;
}

/** A block already in the week plan: the player's local day and wall-clock minute, as stored. */
export interface TakenBlock {
    day: string;
    startMinute: number;
    minutes: number;
}

/**
 * One goal as the scheduler sees it. Times are minutes from the start of the first shown day, on the player's own
 * wall clock; a value may be negative or lie past the shown days.
 */
export interface ScheduleGoal {
    id: string;
    /** Position in the goal tree as listed; the last tie-break. */
    index: number;
    /** Reached or marked done: it needs no time and holds nothing back. */
    finished: boolean;
    parentId?: string;
    dependsOn: readonly string[];
    deadline?: number;
    /** The whole estimated duration; undefined while it is unknown. */
    minutes?: number;
    /** Minutes of this goal already in the week plan, today or later. */
    plannedMinutes: number;
    /** When the last of those planned blocks ends. */
    plannedUntil?: number;
    /** Evidence says it cannot start before this, such as a timer or lockout that is not ready. */
    notBefore?: number;
    /** Expiring evidence is not actionable past this minute (unlike a goal target). */
    expires?: number;
}

export interface ProposedBlock {
    goalId: string;
    day: string;
    startMinute: number;
    minutes: number;
}

export type ScheduleStatus = 'placed' | 'partial' | 'alreadyPlanned' | 'unknownDuration' | 'waiting' | 'noRoom' | 'loop';

/** Why a goal was considered when it was: its own deadline, the deadline of a goal that needs it, or tree order. */
export type OrderBasis = 'ownDeadline' | 'neededBy' | 'tree';

export interface ScheduledGoal {
    goal: ScheduleGoal;
    /** The position in which the goal was considered, from 1. */
    rank: number;
    status: ScheduleStatus;
    basis: OrderBasis;
    /** The deadline that ordered it. */
    dueBy?: number;
    /** The goal whose deadline that is, when it is not its own. */
    neededById?: string;
    /** Unfinished goals it waits on that were placed first. */
    after: string[];
    /** Unfinished goals it waits on that could not be fully placed. */
    blockedBy: string[];
    blocks: ProposedBlock[];
    /** Minutes that did not fit in the play windows of the shown days. */
    missingMinutes: number;
    /** The last block ends after the deadline that ordered it. */
    late: boolean;
}

interface Span {
    from: number;
    to: number;
}

const roundUp = (minute: number): number => Math.ceil(minute / scheduleGrid) * scheduleGrid;
const roundDown = (minute: number): number => Math.floor(minute / scheduleGrid) * scheduleGrid;
const utcDay = (day: string): number => Date.UTC(Number(day.slice(0, 4)), Number(day.slice(5, 7)) - 1, Number(day.slice(8, 10)));

/** Whole days from one calendar date to another. */
export const daysBetween = (first: string, day: string): number => Math.round((utcDay(day) - utcDay(first)) / 86400000);

/** A wall-clock instant as minutes, with the fraction of a minute, from the start of the first shown day in the given time zone. */
export const offsetInZone = (at: Date, timeZone: string, firstDay: string): number => {
    const parts = new Intl.DateTimeFormat('en-US', {
        timeZone, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
    }).formatToParts(at);
    const part = (type: string) => parts.find(entry => entry.type === type)!.value;
    // The formatter drops seconds; they are kept as a fraction so a ready time is rounded up to the grid, never down.
    const fraction = (((at.getTime() % 60000) + 60000) % 60000) / 60000;
    return daysBetween(firstDay, `${part('year')}-${part('month')}-${part('day')}`) * minutesPerDay + Number(part('hour')) * 60 + Number(part('minute')) + fraction;
};

/** The first reason a set of play windows cannot be saved, mirroring the server rule; undefined when it is well formed. */
export const playWindowsProblem = (windows: readonly WeeklyWindow[]): 'shape' | 'tooMany' | 'overlap' | undefined => {
    const wellFormed = (window: WeeklyWindow) => [window.weekday, window.startMinute, window.minutes].every(Number.isInteger)
        && window.weekday >= 0 && window.weekday <= 6 && window.startMinute >= 0 && window.startMinute < minutesPerDay
        && window.minutes >= minimumWindowMinutes && window.startMinute + window.minutes <= minutesPerDay;
    if (!windows.every(wellFormed)) return 'shape';
    for (let weekday = 0; weekday < 7; weekday++) {
        const day = windows.filter(window => window.weekday === weekday).sort((left, right) => left.startMinute - right.startMinute);
        if (day.length > maximumWindowsPerWeekday) return 'tooMany';
        if (day.some((window, index) => index > 0 && day[index - 1].startMinute + day[index - 1].minutes > window.startMinute)) return 'overlap';
    }
    return undefined;
};

/** Include the preceding night: quiet hours belong to the weekday on which they start. */
export const quietBlocks = (dates: readonly string[], quiet?: QuietHours): TakenBlock[] => {
    if (!quiet?.quietEnabled || !dates.length) return [];
    const previous = new Date(utcDay(dates[0]) - 86400000).toISOString().slice(0, 10);
    return [previous, ...dates].filter(day => quiet.daysMask & (1 << new Date(utcDay(day)).getUTCDay()))
        .map(day => ({ day, startMinute: quiet.startMinute, minutes: (quiet.endMinute - quiet.startMinute + minutesPerDay) % minutesPerDay }));
};

/** The play windows of the shown days, from now on, with every planned block cut out. */
const freeSpans = (dates: readonly string[], windows: readonly WeeklyWindow[], taken: readonly TakenBlock[], now: number): Span[] => {
    const busy = taken
        .map(block => {
            const from = daysBetween(dates[0], block.day) * minutesPerDay + block.startMinute;
            return { from, to: from + block.minutes };
        })
        .sort((left, right) => left.from - right.from);
    return dates.flatMap((date, index) => windows
        .filter(window => window.weekday === new Date(utcDay(date)).getUTCDay())
        .sort((left, right) => left.startMinute - right.startMinute)
        .flatMap(window => {
            const open: Span[] = [];
            let from = Math.max(index * minutesPerDay + window.startMinute, now);
            const to = index * minutesPerDay + window.startMinute + window.minutes;
            for (const block of busy) {
                if (block.to <= from || block.from >= to) continue;
                if (block.from > from) open.push({ from, to: block.from });
                from = Math.max(from, block.to);
            }
            if (from < to) open.push({ from, to });
            return open;
        }))
        .map(span => ({ from: roundUp(span.from), to: roundDown(span.to) }))
        .filter(span => span.to - span.from >= minimumBlockMinutes);
};

/** Takes the earliest free time at or after a minute, in as few pieces as the windows allow. */
const allocate = (free: readonly Span[], earliest: number, minutes: number, expires = Infinity): { blocks: Span[]; free: Span[]; missing: number } => {
    let remaining = minutes;
    const blocks: Span[] = [];
    const rest: Span[] = [];
    for (const span of free) {
        let from = Math.max(span.from, roundUp(earliest));
        const limit = Math.min(span.to, roundDown(expires));
        if (remaining <= 0 || limit - from < minimumBlockMinutes) {
            rest.push(span);
            continue;
        }
        if (from > span.from) rest.push({ from: span.from, to: from });
        while (remaining > 0 && limit - from >= minimumBlockMinutes) {
            const length = Math.min(remaining, limit - from, maximumBlockMinutes);
            blocks.push({ from, to: from + length });
            from += length;
            remaining -= length;
        }
        if (span.to > from) rest.push({ from, to: span.to });
    }
    return { blocks, free: rest, missing: remaining };
};

export interface ScheduleInput {
    /** The shown days, in order. */
    dates: readonly string[];
    /** The current wall-clock time as minutes from the start of the first shown day. */
    now: number;
    windows: readonly WeeklyWindow[];
    /** Every planned block of the workspace: the player does one thing at a time, so one character is online at a time. */
    taken: readonly TakenBlock[];
    goals: readonly ScheduleGoal[];
}

/**
 * Proposes when to work on the open goals over the shown days (ADR 0262). Deterministic and explainable; it
 * promises nothing about the game and claims no optimum.
 *
 * What is scheduled: every unfinished goal without unfinished sub-goals. A goal with sub-goals finishes when they do.
 * Order: a goal is considered once everything it or a goal above it waits on has been considered. Among those, the earliest deadline
 * first, where a goal also carries the deadline of any goal that needs it (a parent, or a goal waiting on it);
 * then the order of the goal tree; then the goal id.
 * Placement: the earliest free time in the play windows at or after now, the end of what it waits on, and its
 * not-before evidence. A goal may be split across windows. Blocks never overlap each other or a planned block.
 */
export const proposeSchedule = ({ dates, now, windows, taken, goals }: ScheduleInput): ScheduledGoal[] => {
    if (dates.length === 0) return [];
    const byId = new Map(goals.map(goal => [goal.id, goal]));
    const openChildren = (id: string) => goals.filter(goal => goal.parentId === id && !goal.finished);

    // The goals that must be worked on for a goal to finish: itself, or the leaves below it.
    const leavesOf = (id: string, seen = new Set<string>()): string[] => {
        const goal = byId.get(id);
        if (!goal || goal.finished || seen.has(id)) return [];
        seen.add(id);
        const children = openChildren(id);
        return children.length > 0 ? children.flatMap(child => leavesOf(child.id, seen)) : [id];
    };
    const leaves = goals.filter(goal => !goal.finished && openChildren(goal.id).length === 0);
    // What a goal waits on, its parents wait on too: the work below a goal cannot finish the goal earlier.
    const inherited = (goal: ScheduleGoal, seen = new Set<string>()): string[] => {
        if (seen.has(goal.id)) return [];
        seen.add(goal.id);
        const parent = goal.parentId ? byId.get(goal.parentId) : undefined;
        return [...goal.dependsOn, ...(parent ? inherited(parent, seen) : [])];
    };
    const waitsOn = new Map(leaves.map(leaf => [leaf.id,
        [...new Set(inherited(leaf).flatMap(id => leavesOf(id)))].filter(id => id !== leaf.id)]));

    // A deadline reaches every leaf its goal needs, over the same graph that orders placement: the leaves below the
    // goal, and everything those wait on, including what they inherit from the goals above them.
    const due = new Map<string, { at: number; source: ScheduleGoal }>();
    const claim = (id: string, source: ScheduleGoal) => {
        const current = due.get(id);
        const sooner = !current || source.deadline! < current.at;
        const tie = !!current && source.deadline === current.at && current.source.id !== id;
        if (sooner || (tie && (source.id === id || source.index < current!.source.index))) due.set(id, { at: source.deadline!, source });
    };
    for (const source of goals) {
        if (source.finished || source.deadline === undefined) continue;
        const needed = new Set<string>();
        const queue = leavesOf(source.id);
        while (queue.length > 0) {
            const id = queue.pop()!;
            if (needed.has(id)) continue;
            needed.add(id);
            claim(id, source);
            queue.push(...(waitsOn.get(id) ?? []));
        }
    }

    const pending = [...leaves].sort((left, right) =>
        (due.get(left.id)?.at ?? Infinity) - (due.get(right.id)?.at ?? Infinity) || left.index - right.index || left.id.localeCompare(right.id));
    const start = roundUp(now);
    let free = freeSpans(dates, windows, taken, start);
    const results = new Map<string, ScheduledGoal>();
    const finishedAt = new Map<string, number>();
    const toBlock = (goalId: string, span: Span): ProposedBlock =>
        ({ goalId, day: dates[Math.floor(span.from / minutesPerDay)], startMinute: span.from % minutesPerDay, minutes: span.to - span.from });

    while (pending.length > 0) {
        const position = pending.findIndex(goal => waitsOn.get(goal.id)!.every(id => results.has(id)));
        const [goal] = pending.splice(Math.max(position, 0), 1);
        const order = due.get(goal.id);
        const prerequisites = waitsOn.get(goal.id)!;
        const blockedBy = prerequisites.filter(id => !finishedAt.has(id));
        const result: ScheduledGoal = {
            goal,
            rank: results.size + 1,
            status: 'placed',
            basis: !order ? 'tree' : order.source.id === goal.id ? 'ownDeadline' : 'neededBy',
            dueBy: order?.at,
            neededById: order && order.source.id !== goal.id ? order.source.id : undefined,
            after: prerequisites.filter(id => finishedAt.has(id)),
            blockedBy,
            blocks: [],
            missingMinutes: 0,
            late: false,
        };
        results.set(goal.id, result);
        const remaining = goal.minutes === undefined ? 0 : roundUp(Math.max(0, goal.minutes - goal.plannedMinutes));
        if (position < 0) result.status = 'loop';
        else if (goal.minutes === undefined) result.status = 'unknownDuration';
        else if (blockedBy.length > 0) result.status = 'waiting';
        else if (remaining === 0) {
            result.status = 'alreadyPlanned';
            finishedAt.set(goal.id, goal.plannedUntil ?? start);
        } else {
            const earliest = Math.max(start, goal.notBefore ?? start, ...prerequisites.map(id => finishedAt.get(id)!));
            const allocation = allocate(free, earliest, remaining, goal.expires);
            free = allocation.free;
            result.blocks = allocation.blocks.map(span => toBlock(goal.id, span));
            result.missingMinutes = allocation.missing;
            result.status = allocation.blocks.length === 0 ? 'noRoom' : allocation.missing > 0 ? 'partial' : 'placed';
            const end = Math.max(goal.plannedUntil ?? start, ...allocation.blocks.map(span => span.to));
            if (result.status === 'placed') finishedAt.set(goal.id, end);
            result.late = allocation.blocks.length > 0 && result.dueBy !== undefined && end > result.dueBy;
        }
    }
    return [...results.values()];
};
