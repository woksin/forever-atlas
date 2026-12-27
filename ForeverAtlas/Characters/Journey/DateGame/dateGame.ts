// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { repeatableShuffle } from '../../../Groups/repeatableShuffle.ts';

export const roundsPerGame = 5;

/** Closer than a day is hard to remember and not much fun to be wrong about. */
const smallestGapMilliseconds = 24 * 60 * 60 * 1000;
const attempts = 50;

export interface GameMoment {
    key: string;
    label: string;
    at: Date | string;
    isLevel: boolean;
}

export type Round = readonly [GameMoment, GameMoment];

const timeOf = (moment: GameMoment) => new Date(moment.at).getTime();

export const isEarlier = (moment: GameMoment, other: GameMoment) => timeOf(moment) < timeOf(other);

/** Two levels answer themselves, and two moments with the same words cannot be told apart. */
const canMeet = (first: GameMoment, second: GameMoment) =>
    !(first.isLevel && second.isLevel) && first.label !== second.label && Math.abs(timeOf(first) - timeOf(second)) >= smallestGapMilliseconds;

/** How many more moments a game needs. A round holds at most one level, so levels beyond one per round do not count. */
export const missingMoments = (moments: readonly GameMoment[]) => {
    const levels = moments.filter(moment => moment.isLevel).length;
    return Math.max(0, 2 * roundsPerGame - Math.min(levels, roundsPerGame) - (moments.length - levels));
};

const pairUp = (order: readonly GameMoment[]): Round[] | undefined => {
    const left = [...order];
    const rounds: Round[] = [];
    while (left.length && rounds.length < roundsPerGame) {
        const first = left.shift()!;
        const other = left.findIndex(moment => canMeet(first, moment));
        if (other >= 0) rounds.push([first, ...left.splice(other, 1)] as unknown as Round);
    }
    return rounds.length === roundsPerGame ? rounds : undefined;
};

/** Five rounds without a repeated moment, or undefined when the moments cannot be paired. The same key gives the same game. */
export const buildGame = (moments: readonly GameMoment[], key: string): Round[] | undefined => {
    if (missingMoments(moments)) return undefined;
    const byKey = new Map(moments.map(moment => [moment.key, moment]));
    const keys = [...byKey.keys()].sort();
    // An unlucky order can leave the last moments too close together, so try a few.
    for (let attempt = 0; attempt < attempts; attempt++) {
        const rounds = pairUp(repeatableShuffle(`${key}:${attempt}`, keys).map(id => byKey.get(id)!));
        if (rounds) return rounds;
    }
    return undefined;
};
