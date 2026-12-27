// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Levels as the runs they form, so 2, 3, 4 and 7 read `2–4, 7`. */
export const levelRanges = (levels: readonly number[], format: (level: number) => string): string => {
    const runs: [number, number][] = [];
    for (const level of [...new Set(levels)].sort((left, right) => left - right)) {
        const run = runs[runs.length - 1];
        if (run && level === run[1] + 1) run[1] = level;
        else runs.push([level, level]);
    }
    return runs.map(([from, to]) => from === to ? format(from) : `${format(from)}–${format(to)}`).join(', ');
};
