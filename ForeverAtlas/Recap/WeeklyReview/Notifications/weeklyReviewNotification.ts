// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { isoWeekEnd, isoWeekStart, recapPreviousRange } from '../../recapPeriod.ts';

export const lastEndedReviewWeek = (today: string) => {
    const start = isoWeekStart(today);
    return recapPreviousRange({ start, end: isoWeekEnd(start) });
};

/** Use the ISO Monday as the key; the dispatcher scopes it to the workspace and category. */
export const weeklyReviewCandidateKey = (today: string, week: { start: string; end: string }, alreadyShown: boolean) =>
    week.end < today && !alreadyShown ? week.start : undefined;
