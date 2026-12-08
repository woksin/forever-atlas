// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { DeliveryPolicy } from './DeliveryPolicy';
import type { SetNotificationDeliveryPreferences } from './Preferences';

type Draft = Omit<DeliveryPolicy, 'startMinute' | 'endMinute'> & { start: string; end: string };
type SaveCommand = Pick<SetNotificationDeliveryPreferences, 'workspaceId' | keyof DeliveryPolicy | 'execute'>;

const asTime = (minute: number) => `${Math.floor(minute / 60).toString().padStart(2, '0')}:${(minute % 60).toString().padStart(2, '0')}`;
const asMinute = (time: string) => {
    const [hours, minutes] = time.split(':').map(Number);
    return hours * 60 + minutes;
};

export class NotificationDeliverySettingsViewModel {
    private edits: Partial<Draft> = {};
    feedback: 'idle' | 'saving' | 'saved' | 'failed' = 'idle';

    stateFor({ startMinute, endMinute, ...policy }: DeliveryPolicy, readOnly: boolean) {
        // Only explicit edits override incoming policy, including after a save or a refusal.
        const draft = { ...policy, start: asTime(startMinute), end: asTime(endMinute), ...this.edits };
        const validTimes = draft.start !== '' && draft.end !== '' && (!draft.quietEnabled || draft.start !== draft.end);
        const validDays = !draft.quietEnabled || draft.daysMask !== 0;
        const saving = this.feedback === 'saving';
        const disabled = readOnly || saving;
        return { draft, validTimes, validDays, saving, disabled, canSave: !disabled && validTimes && validDays };
    }

    change(patch: Partial<Draft>) {
        this.edits = { ...this.edits, ...patch };
        this.feedback = 'idle';
    }

    toggleDay(policy: DeliveryPolicy, day: number) {
        const daysMask = this.edits.daysMask ?? policy.daysMask;
        this.change({ daysMask: daysMask ^ (1 << day) });
    }

    async save(policy: DeliveryPolicy, workspaceId: SaveCommand['workspaceId'], readOnly: boolean, command: SaveCommand) {
        const { canSave, draft } = this.stateFor(policy, readOnly);
        if (!canSave) return;

        this.feedback = 'saving';
        command.workspaceId = workspaceId;
        command.quietEnabled = draft.quietEnabled;
        command.startMinute = asMinute(draft.start);
        command.endMinute = asMinute(draft.end);
        command.daysMask = draft.daysMask;
        command.groupingEnabled = draft.groupingEnabled;
        try {
            this.feedback = (await command.execute()).isSuccess ? 'saved' : 'failed';
        } catch {
            this.feedback = 'failed';
        }
    }
}
