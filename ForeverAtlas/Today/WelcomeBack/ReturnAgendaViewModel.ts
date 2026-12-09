// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { applyBulkEdit, maxBulkChanges } from '../../Design/BulkEdit/bulkEdit';
import type { ReturnReminder, ReturnTimer } from './Reading/Reading';
import type { ReconcileAgenda } from './Reconciling/Reconciling';

/** What one reconcile step covers and how the dialog reacts to it. */
export interface ReconcileRequest {
    workspaceId: Guid;
    reminders: readonly ReturnReminder[];
    timers: readonly ReturnTimer[];
    /** Re-date the selection instead of dismissing it. */
    redate: boolean;
    busy: boolean;
    failure: string;
    onBusy: (busy: boolean) => void;
    /** Called with the correlation IDs of the commands that went through, after the selection was cleared. */
    onApplied: (correlationIds: string[]) => void;
    clearSelection: () => void;
}

/** Holds the new date being typed and the refusal of the last reconcile of reminders and timers the user was away from. */
export class ReturnAgendaViewModel {
    draft = '';
    error: string | undefined = undefined;

    setDraft(draft: string) {
        this.draft = draft;
    }

    canRedate(now = Date.now()) {
        return +new Date(this.draft) > now;
    }

    async apply(command: ReconcileAgenda, request: ReconcileRequest) {
        const count = request.reminders.length + request.timers.length;
        if (request.busy || count === 0 || count > maxBulkChanges || (request.redate && !this.canRedate())) return;
        const date = new Date(this.draft);
        request.onBusy(true);
        this.error = undefined;
        try {
            let correlationIds: string[] = [];
            const result = await applyBulkEdit(() => {
                command.workspaceId = request.workspaceId;
                command.reminders = request.reminders.map(row => ({ id: row.id, expectedDueAt: row.dueAt, occurrenceDueAt: row.occurrenceDueAt ?? undefined }));
                command.timers = request.timers.map(row => ({ id: row.id, readyAt: row.at, recordedAt: row.recordedAt }));
                command.redateTo = request.redate ? date : undefined;
                return command.execute();
            }, request.failure, ids => correlationIds = ids);
            if (result.error) this.error = result.error;
            else { request.clearSelection(); request.onApplied(correlationIds); }
        } finally {
            request.onBusy(false);
        }
    }
}
