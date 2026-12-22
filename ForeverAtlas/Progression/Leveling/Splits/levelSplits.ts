// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CharacterPlayedTimeRow, LevelTimelineEntry } from '../PlayedTime';
import type { SplitDocument } from './SplitDocument';

type CompletedSplit = LevelTimelineEntry & { playedSeconds: number };

const isCompletedSplit = (entry: LevelTimelineEntry): entry is CompletedSplit => !entry.isCurrent && entry.playedSeconds != null;

const hasComparableTimeline = ({ timeline }: CharacterPlayedTimeRow) => {
    const completed = timeline.filter(isCompletedSplit);
    return timeline.length > 0 && (completed.length === 0 || completed.some(split => !split.isEstimate));
};

const beatsBest = (split: CompletedSplit, best: CompletedSplit) => {
    if (split.playedSeconds !== best.playedSeconds) return split.playedSeconds < best.playedSeconds;
    return best.isEstimate && !split.isEstimate;
};

export const bestSplits = (timelines: ReadonlyArray<readonly LevelTimelineEntry[]>) => {
    const best = new Map<number, CompletedSplit>();
    for (const timeline of timelines) {
        for (const split of timeline) {
            if (!isCompletedSplit(split)) continue;
            const previous = best.get(split.level);
            if (!previous || beatsBest(split, previous)) best.set(split.level, split);
        }
    }
    return best;
};

export const sumOfBest = (best: ReadonlyMap<number, CompletedSplit>, maxLevel: number) => {
    let seconds = 0;
    for (let level = 1; level <= maxLevel; level++) {
        const split = best.get(level);
        if (!split) return { kind: 'unknown' as const, level };
        seconds += split.playedSeconds;
    }
    return { kind: 'complete' as const, seconds };
};

export const deltas = (timeline: readonly LevelTimelineEntry[], best: ReadonlyMap<number, CompletedSplit>) => {
    const result = new Map<number, number>();
    for (const split of timeline) {
        const benchmark = best.get(split.level);
        if (isCompletedSplit(split) && benchmark) result.set(split.level, split.playedSeconds - benchmark.playedSeconds);
    }
    return result;
};

export const possibleSaving = (levelDeltas: ReadonlyMap<number, number>) =>
    levelDeltas.size > 0 ? Array.from(levelDeltas.values()).reduce((total, delta) => total + delta, 0) : undefined;

const compareFriend = ({ nickname, ruleset, levels }: SplitDocument, best: ReadonlyMap<number, CompletedSplit>) => {
    const entries = new Map(levels.map(split => [split.level, split]));
    const levelDeltas = new Map<number, number>();
    for (const { level, seconds } of levels) {
        const benchmark = best.get(level);
        if (benchmark) levelDeltas.set(level, seconds - benchmark.playedSeconds);
    }
    return { nickname, ruleset, entries, levelDeltas };
};

export const compareLevelSplits = (rows: readonly CharacterPlayedTimeRow[], friends: readonly SplitDocument[] = []) => {
    const characters = rows.filter(hasComparableTimeline);
    const best = bestSplits(characters.map(row => row.timeline));
    let maxLevel = 0;
    const columns = characters.map(({ id, name, isDemo, timeline }) => {
        const entries = new Map<number, LevelTimelineEntry>();
        for (const entry of timeline) {
            entries.set(entry.level, entry);
            maxLevel = Math.max(maxLevel, entry.level);
        }
        const levelDeltas = deltas(timeline, best);
        return { id, name, isDemo, entries, levelDeltas, saving: possibleSaving(levelDeltas) };
    });
    const ownLevels = Array.from({ length: maxLevel }, (_, index) => index + 1);
    const friendLevels = friends.flatMap(friend => friend.levels.map(split => split.level));
    const levels = [...new Set([...ownLevels, ...friendLevels])].sort((a, b) => a - b);
    return { columns, best, levels, total: sumOfBest(best, maxLevel), friendColumns: friends.map(friend => compareFriend(friend, best)) };
};
