// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { CollectionKind } from '../CollectionKind';

export interface CollectionGoalDraft {
    kind: CollectionKind;
    collectibleId: number | null;
    minutes: number | null;
    sharedRun: number | null;
}

export const largestId = 2147483647;
export const longestBlockMinutes = 480;

export const isWholeUpTo = (value: number | null, maximum: number) => value !== null && Number.isInteger(value) && value >= 1 && value <= maximum;

/** The shared run is optional; the collectible and the minutes are not. */
export const isReadyDraft = ({ collectibleId, minutes, sharedRun }: CollectionGoalDraft) =>
    isWholeUpTo(collectibleId, largestId) && isWholeUpTo(minutes, longestBlockMinutes) && (sharedRun === null || isWholeUpTo(sharedRun, largestId));
