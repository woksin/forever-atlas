// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { withViewModel } from '@cratis/arc.react.mvvm';
import type { Guid } from '@cratis/fundamentals';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { MigrateEquipmentWarningsViewModel } from './MigrateEquipmentWarningsViewModel';
import { EquipmentWarningsInWorkspace, SetEquipmentWarnings } from './Preferences/Preferences';

const LegacyEquipmentWarnings = withViewModel<MigrateEquipmentWarningsViewModel, { workspaceId: Guid }>(MigrateEquipmentWarningsViewModel, ({ viewModel: migration, props: { workspaceId } }) => {
    const [query] = EquipmentWarningsInWorkspace.use({ workspaceId });
    const [command] = SetEquipmentWarnings.use();
    const settled = query.isSuccess && !query.isPerforming;
    const stored = query.data.find(row => row.id.toString() === workspaceId.toString());

    useEffect(() => migration.migrate(settled, stored, workspaceId, command), [migration, workspaceId, settled, stored, command]);

    return null;
});

export const MigrateEquipmentWarnings = () => {
    const { selected } = useSelectedWorkspace();
    return selected ? <LegacyEquipmentWarnings key={selected.id.toString()} workspaceId={selected.id} /> : null;
};
