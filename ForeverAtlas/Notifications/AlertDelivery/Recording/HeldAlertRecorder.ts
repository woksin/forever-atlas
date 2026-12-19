// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Guid } from '@cratis/fundamentals';
import type { NotificationCandidate } from '../../NotificationCandidate';
import type { NotificationCategory } from '../../NotificationCategory';

export type HoldReason = 'quiet-hours' | 'permission-blocked';

interface RecordHeldAlertCommand {
    workspaceId: Guid;
    key: string;
    kind: string;
    reason: string;
    title: string;
    detail: string;
    characterId?: Guid;
    at: Date;
    localOffsetMinutes: number;
    execute(): Promise<{ isSuccess: boolean; validationResults: readonly { reason?: string; reasonDetail?: string | null }[] }>;
}

/** A proxy has mutable inputs; serialize writes and suppress repeated candidate snapshots on this local day. */
export class HeldAlertRecorder {
    private pending = Promise.resolve();
    private day?: string;
    private readonly recorded = new Set<string>();

    private readonly command: RecordHeldAlertCommand;
    private readonly failed: (workspaceId: string) => void;

    constructor(command: RecordHeldAlertCommand, failed: (workspaceId: string) => void) {
        this.command = command;
        this.failed = failed;
    }

    record(workspaceId: Guid, kind: NotificationCategory, candidate: NotificationCandidate, reason: HoldReason, at: Date) {
        const id = workspaceId.toString();
        const offset = -at.getTimezoneOffset();
        const day = new Date(+at + offset * 60000).toISOString().slice(0, 10);
        if (day !== this.day) {
            this.recorded.clear();
            this.day = day;
        }
        const key = JSON.stringify([id, kind, candidate.key, reason]);
        if (this.recorded.has(key)) return;
        this.recorded.add(key);

        this.pending = this.pending.then(async () => {
            const command = this.command;
            try {
                command.workspaceId = workspaceId;
                command.key = candidate.key;
                command.kind = kind;
                command.reason = reason;
                command.title = candidate.title.slice(0, 160);
                command.detail = candidate.body.slice(0, 2048);
                command.characterId = candidate.characterId ? Guid.parse(candidate.characterId) : undefined;
                command.at = at;
                command.localOffsetMinutes = offset;
                if (await this.execute()) return;
            } catch {
                // A lost log entry must not cause another desktop delivery.
            }
            this.failed(id);
        });
        return this.pending;
    }

    private async execute() {
        const result = await this.command.execute();
        if (this.wasRecorded(result)) return true;
        return result.validationResults.some(finding => finding.reason === 'concurrencyViolation') &&
            this.wasRecorded(await this.command.execute());
    }

    private wasRecorded(result: Awaited<ReturnType<RecordHeldAlertCommand['execute']>>) {
        return result.isSuccess || result.validationResults.some(finding =>
            finding.reason === 'constraintViolation' && finding.reasonDetail === 'browser-alert-held-back');
    }
}
