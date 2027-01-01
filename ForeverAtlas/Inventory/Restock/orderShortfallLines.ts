// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

const rank = (state: string) => state === 'short' ? 0 : state === 'met' ? 2 : 1;

/** Keep the source order within short, unknown and at target. */
export const orderShortfallLines = <T extends { state: string }>(lines: readonly T[]): T[] =>
    [...lines].sort((left, right) => rank(left.state) - rank(right.state));
