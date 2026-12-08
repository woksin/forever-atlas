// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import type { SettingChange, SettingChangeGroup } from './settingChanges';

export interface ResetState {
    group: string;
    row: string;
    name: string;
    phase: 'sending' | 'waiting' | 'done' | 'failed';
}

const confirmationWindowMs = 5000;

/** Resets one changed setting at a time and waits for the read model to show it is back to its default. */
@injectable()
export class SettingsChangesViewModel {
    reset: ResetState | undefined = undefined;

    get busy() {
        return this.reset?.phase === 'sending' || this.reset?.phase === 'waiting';
    }

    /** Whether the reset row's group has been read again and no longer lists the row as changed. */
    isConfirmed(groups: SettingChangeGroup[]) {
        const group = groups.find(candidate => candidate.id === this.reset?.group);
        const rowStillChanged = !!group?.rows.some(row => row.id === this.reset?.row);
        return !!group && (!group.status || group.status === 'ready') && !rowStillChanged;
    }

    // A successful command can precede its read model update. Don't use the old
    // snapshot to issue another reset (some commands replace an entire policy).
    /** Settles a waiting reset: done once confirmed, failed when confirmation does not come in time. Returns the cleanup. */
    observe(confirmed: boolean) {
        const current = this.reset;
        if (current?.phase !== 'waiting') return undefined;
        if (confirmed) {
            this.reset = { ...current, phase: 'done' };
            return undefined;
        }
        const timeout = window.setTimeout(() => { this.reset = { ...current, phase: 'failed' }; }, confirmationWindowMs);
        return () => window.clearTimeout(timeout);
    }

    async restore(groupId: string, row: SettingChange) {
        if (this.busy) return;
        const attempt: ResetState = { group: groupId, row: row.id, name: row.name, phase: 'sending' };
        this.reset = attempt;
        try {
            const prepared = await row.reset();
            const result = prepared && 'execute' in prepared ? await prepared.execute() : undefined;
            this.reset = { ...attempt, phase: !result || result.isSuccess ? 'waiting' : 'failed' };
        } catch {
            this.reset = { ...attempt, phase: 'failed' };
        }
    }
}
