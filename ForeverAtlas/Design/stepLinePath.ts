// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ChartSample } from './chartSummary';

const windowMs = 90 * 24 * 60 * 60 * 1000;

export const recentStepSamples = (samples: readonly ChartSample[], now = Date.now()) => samples
    .filter(({ at }) => at >= now - windowMs && at <= now)
    .map(({ at, value }) => ({ at, value: value != null && Number.isFinite(value) ? value : null }))
    .sort((a, b) => a.at - b.at);

/** Dates are proportional. Each missing reading starts a new subpath at the next observed point. */
export const stepLinePath = (samples: ReturnType<typeof recentStepSamples>, width: number, height: number) => {
    const first = samples[0]?.at ?? 0;
    const last = samples[samples.length - 1]?.at ?? first;
    const values = samples.flatMap(({ value }) => value == null ? [] : [value]);
    const low = Math.min(...values);
    const high = Math.max(...values);
    const points: { x: number; y: number; at: number }[] = [];
    let connected = false;
    const path = samples.map(({ at, value }) => {
        if (value == null) {
            connected = false;
            return '';
        }
        const x = first === last ? width / 2 : width * ((at - first) / (last - first));
        const y = low === high ? height / 2 : height * ((high - value) / (high - low));
        points.push({ x, y, at });
        const segment = connected ? `H${x}V${y}` : `M${x},${y}`;
        connected = true;
        return segment;
    }).join('');
    return { path, points };
};
