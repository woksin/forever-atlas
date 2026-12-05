// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { JourneyMomentKind } from '../JourneyMoment';

export type MomentLike = { kind: JourneyMomentKind; occurredAt: Date | string; number?: number | null };

export type LevelDuration = { level: number; seconds: number };

/**
 * Time between consecutive levels, from the game timestamps of the level-ups. A level is only measured when the
 * previous level's moment is present too, so a first imported level has no duration.
 */
export const timeToLevel = (moments: readonly MomentLike[]): LevelDuration[] => {
    const reached = new Map<number, number>();
    for (const moment of moments) {
        if (moment.kind !== JourneyMomentKind.levelReached || !moment.number) continue;
        const at = new Date(moment.occurredAt).getTime();
        const earlier = reached.get(moment.number);
        if (earlier === undefined || at < earlier) reached.set(moment.number, at);
    }

    return [...reached.entries()]
        .sort(([left], [right]) => left - right)
        .flatMap(([level, at]) => {
            const previous = reached.get(level - 1);
            return previous === undefined || at < previous ? [] : [{ level, seconds: Math.round((at - previous) / 1000) }];
        });
};

export const formatDuration = (seconds: number): string => {
    const days = Math.floor(seconds / 86400);
    const hours = Math.floor((seconds % 86400) / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    if (days > 0) return `${days}d ${hours}h`;
    if (hours > 0) return `${hours}h ${minutes}m`;
    return `${minutes}m`;
};
