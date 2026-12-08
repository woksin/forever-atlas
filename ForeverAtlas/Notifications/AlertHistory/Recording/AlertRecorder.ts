// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { NotificationCandidate } from '../../NotificationCandidate';
import type { NotificationCategory } from '../../NotificationCategory';

export interface RecordAlertCommand {
    workspaceId: Guid;
    key: string;
    kind: NotificationCategory;
    title: string;
    detail: string;
    characterId?: Guid;
    firedAt: Date;
    execute(): Promise<{ isSuccess: boolean; validationResults: readonly { reason?: string }[] }>;
}

/** Records fired alerts one at a time through one command proxy. */
export class AlertRecorder {
    private pending: Promise<void> = Promise.resolve();

    private readonly command: RecordAlertCommand;
    private readonly failed: (workspaceId: string) => void;

    constructor(command: RecordAlertCommand, failed: (workspaceId: string) => void) {
        this.command = command;
        this.failed = failed;
    }

    record(workspaceId: Guid, kind: NotificationCategory, candidate: NotificationCandidate, firedAt: Date) {
        const command = this.command;
        // Reuse one proxy without overlapping its mutable inputs or competing for the workspace index within this tab.
        this.pending = this.pending.then(async () => {
            try {
                command.workspaceId = workspaceId;
                command.key = candidate.key;
                command.kind = kind;
                command.title = candidate.title;
                command.detail = candidate.body;
                command.characterId = candidate.characterId ? Guid.parse(candidate.characterId) : undefined;
                command.firedAt = firedAt;

                const result = await command.execute();
                if (result.isSuccess) return;
                // Another tab may have recorded this occurrence or updated the workspace. Re-decide once on fresh state.
                if (result.validationResults.some(finding => finding.reason === 'concurrencyViolation') && (await command.execute()).isSuccess) return;
            } catch {
                // The alert was already handled. Report an incomplete history rather than delivering it again.
            }
            this.failed(workspaceId.toString());
        });
    }
}
