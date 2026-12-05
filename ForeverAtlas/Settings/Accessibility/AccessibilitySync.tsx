// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import type { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { AccessibilityForWorkspace } from './Preferences/Preferences';
import { displayFromServer } from './preferenceMapping';

const WorkspaceAccessibility = ({ workspaceId }: { workspaceId: Guid }) => {
    const { apply } = useAccessibility();
    const [result] = AccessibilityForWorkspace.use({ workspaceId });
    const stored = result.data.find(row => row.id.toString() === workspaceId.toString());
    const settled = result.isSuccess;

    useEffect(() => () => apply(undefined), [apply]);

    useEffect(() => {
        if (!settled) return;
        apply(stored ? displayFromServer(stored) : undefined);
    }, [apply, settled, stored]);

    return null;
};

/** Renders nothing. Applies the selected workspace's preferences to the theme; with no workspace only device overrides and defaults apply. */
export const AccessibilitySync = () => {
    const { selected } = useSelectedWorkspace();
    const selectedId = selected?.id;

    return selectedId ? <WorkspaceAccessibility key={selectedId.toString()} workspaceId={selectedId} /> : null;
};
