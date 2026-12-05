// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect, useRef } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { readStoredEquipmentAuditPreferences } from '../../Characters/Equipment/Audit/equipmentPreferences';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { EquipmentWarningsInWorkspace, SetEquipmentWarnings } from './Preferences/Preferences';

const LegacyEquipmentWarnings = ({ workspaceId }: { workspaceId: Guid }) => {
    const [query] = EquipmentWarningsInWorkspace.use({ workspaceId });
    const [command] = SetEquipmentWarnings.use();
    const started = useRef(false);
    const settled = query.isSuccess && !query.isPerforming;
    const stored = query.data.find(row => row.id.toString() === workspaceId.toString());

    useEffect(() => {
        if (!settled || stored || started.current) return;
        const legacy = readStoredEquipmentAuditPreferences(workspaceId.toString());
        if (!legacy) return;
        started.current = true;
        command.workspaceId = workspaceId;
        command.repairThreshold = legacy.repairThreshold;
        command.enchantSlots = [...new Set(legacy.enchantSlots)];
        command.onlyIfUnset = true;
        // Retain the old value if the request fails. A saved workspace row ends migration.
        void command.execute().catch(() => { /* A later workspace load can retry. */ });
    }, [workspaceId, settled, stored, command]);

    return null;
};

export const MigrateEquipmentWarnings = () => {
    const { selected } = useSelectedWorkspace();
    return selected ? <LegacyEquipmentWarnings key={selected.id.toString()} workspaceId={selected.id} /> : null;
};
