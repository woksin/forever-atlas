// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { defaultEquipmentAuditPreferences } from '../../Characters/Equipment/Audit/equipmentPreferences';
import { EquipmentWarningsInWorkspace } from './Preferences/Preferences';

export const useEquipmentWarnings = (workspaceId: Guid) => {
    const [query] = EquipmentWarningsInWorkspace.use({ workspaceId });
    const saved = query.data.find(row => row.id.toString() === workspaceId.toString());
    return { query, policy: saved ?? defaultEquipmentAuditPreferences };
};
