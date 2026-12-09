// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { defaultRepairThreshold, parseEnchantSlots, parseRepairThreshold } from '../../../Characters/Equipment/Audit/equipmentPreferences';
import { idleFeedback, performCommand } from '../../../Design/Commands/commandFeedback';
import type { SetEquipmentWarnings } from './Preferences';

/** Holds the repair threshold and enchant slot drafts of the workspace's equipment warnings and the feedback of saving them. */
@injectable()
export class EquipmentWarningsPanelViewModel {
    repair = String(defaultRepairThreshold);
    slots = '';
    readonly saving = idleFeedback();

    get threshold() {
        return parseRepairThreshold(this.repair);
    }

    get enchants() {
        return parseEnchantSlots(this.slots);
    }

    get isValid() {
        return this.threshold !== undefined && this.enchants !== undefined;
    }

    get busy() {
        return this.saving.busy;
    }

    get error() {
        return this.saving.errors.join(' ') || undefined;
    }

    /** Starts the drafts over from what is stored. */
    load(stored: { repairThreshold?: number; enchantSlots: readonly number[] } | undefined) {
        this.repair = String(stored?.repairThreshold ?? defaultRepairThreshold);
        this.slots = stored?.enchantSlots.join(', ') ?? '';
    }

    setRepair(repair: string) {
        this.repair = repair;
    }

    setSlots(slots: string) {
        this.slots = slots;
    }

    async save(command: SetEquipmentWarnings, workspaceId: SetEquipmentWarnings['workspaceId'], failure: string) {
        const { threshold, enchants } = this;
        if (threshold === undefined || enchants === undefined || this.busy) return;
        await performCommand(this.saving, () => {
            command.workspaceId = workspaceId;
            command.repairThreshold = threshold;
            command.enchantSlots = enchants;
            command.onlyIfUnset = false;
            return command.execute();
        }, failure);
    }
}
