// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { injectable } from 'tsyringe';
import { readStoredEquipmentAuditPreferences } from '../../Characters/Equipment/Audit/equipmentPreferences';
import type { SetEquipmentWarnings } from './Preferences/Preferences';

/** Moves equipment warnings stored in this browser to the workspace once, unless the workspace already has its own. */
@injectable()
export class MigrateEquipmentWarningsViewModel {
    private started = false;

    migrate(settled: boolean, stored: unknown, workspaceId: SetEquipmentWarnings['workspaceId'], command: SetEquipmentWarnings) {
        if (!settled || stored || this.started) return;
        const legacy = readStoredEquipmentAuditPreferences(workspaceId.toString());
        if (!legacy) return;
        this.started = true;
        command.workspaceId = workspaceId;
        command.repairThreshold = legacy.repairThreshold;
        command.enchantSlots = [...new Set(legacy.enchantSlots)];
        command.onlyIfUnset = true;
        // Retain the old value if the request fails. A saved workspace row ends migration.
        void command.execute().catch(() => { /* A later workspace load can retry. */ });
    }
}
