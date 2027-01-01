// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

/** Put quests known to be ready first without changing the log's order among the other quests. */
export const readyToTurnInFirst = <T extends { ready?: boolean | null }>(entries: readonly T[]): T[] =>
    [...entries].sort((a, b) => Number(b.ready === true) - Number(a.ready === true));
