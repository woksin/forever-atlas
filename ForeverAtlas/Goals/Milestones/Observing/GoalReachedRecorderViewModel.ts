// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { goalKey } from '../../goalProgress';
import type { GoalKind } from '../GoalKind';
import type { RecordGoalsReached } from './Observing';

/** Sends first-seen milestones. Which goals were already sent is the view's plain (non-rendering) record, so a failed send retries on the next load, not in a render loop. */
export class GoalReachedRecorderViewModel {
    /** Best effort: a refused or failed send is forgotten so the next load tries again. */
    async record(command: RecordGoalsReached, workspaceId: Guid, kind: GoalKind, ids: Guid[], sent: Set<string>) {
        const unsent = ids.filter(id => !sent.has(goalKey(kind, id)));
        if (!unsent.length) return;
        unsent.forEach(id => sent.add(goalKey(kind, id)));
        let recorded = false;
        try {
            command.workspaceId = workspaceId;
            command.kind = kind;
            command.goalIds = unsent;
            recorded = (await command.execute()).isSuccess;
        } catch {
            // Pending observations can be tried again on the next load.
        }
        if (!recorded) unsent.forEach(id => sent.delete(goalKey(kind, id)));
    }
}
