// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** The reasons worth a line in a row. When nothing is scored, "no weights" is already said once above the table. */
export const gearReasons = <T extends { key: string }>(reasons: readonly T[], scored: boolean): T[] =>
    reasons.filter(reason => scored || reason.key !== 'gear.not-scored-no-weights');
