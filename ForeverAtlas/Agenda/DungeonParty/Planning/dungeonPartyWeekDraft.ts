// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { WeekBlockDraft } from '../../Week/WeekPlanner';
import { maximumBlockTitle } from '../../Week/weekPlan';

/** Router state carries only the title. A different workspace must never adopt the draft. */
export const dungeonPartyWeekDraft = (state: unknown, workspace: string, day: string): WeekBlockDraft | undefined => {
    if (!state || typeof state !== 'object' || !('dungeonPartyBlock' in state)) return;
    const draft = state.dungeonPartyBlock;
    if (!draft || typeof draft !== 'object' || !('workspace' in draft) || draft.workspace !== workspace ||
        !('title' in draft) || typeof draft.title !== 'string') return;
    const title = draft.title.trim();
    if (!title || title.length > maximumBlockTitle || /\p{Cc}/u.test(title)) return;
    return { kind: 'other', title, characterId: '', day, start: '19:00', minutes: '60', source: 'manual' };
};
