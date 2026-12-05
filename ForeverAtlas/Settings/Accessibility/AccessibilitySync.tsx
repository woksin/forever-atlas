// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useEffect } from 'react';
import { Guid } from '@cratis/fundamentals';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { AccessibilityForWorkspace } from './Preferences/Preferences';
import { contrastFromServer, motionFromServer, timeFromServer } from './preferenceMapping';

const WorkspaceAccessibility = ({ workspaceId }: { workspaceId: Guid }) => {
    const { apply } = useAccessibility();
    const [result] = AccessibilityForWorkspace.use({ workspaceId });
    const stored = result.data[0];
    const settled = result.isSuccess;

    useEffect(() => {
        if (!settled) return;
        apply(stored ? {
            reducedMotion: motionFromServer[stored.reducedMotion],
            contrast: contrastFromServer[stored.contrast],
            textScalePercent: stored.textScalePercent,
            timeFormat: timeFromServer[stored.timeFormat],
        } : undefined);
    }, [apply, settled, stored]);

    return null;
};

/** Renders nothing. Applies the selected workspace's preferences to the theme; with no workspace the OS defaults apply. */
export const AccessibilitySync = () => {
    const { selected } = useSelectedWorkspace();
    const { apply } = useAccessibility();
    const selectedId = selected?.id;

    useEffect(() => {
        if (!selectedId) apply(undefined);
    }, [apply, selectedId]);

    return selectedId ? <WorkspaceAccessibility key={selectedId.toString()} workspaceId={selectedId} /> : null;
};
