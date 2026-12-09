// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { Guid } from '@cratis/fundamentals';
import { BuildMarkersForWorkspace } from './BuildMarkers';
import type { BuildMarker } from './BuildMarkers';

const none: readonly BuildMarker[] = [];

export const useBuildMarkers = (workspaceId?: Guid): readonly BuildMarker[] => {
    const [result] = BuildMarkersForWorkspace.when(workspaceId !== undefined).use(workspaceId ? { workspaceId } : undefined);
    const data = result.isReady && result.hasData ? result.data : undefined;
    if (!workspaceId || !data) return none;
    return data.workspaceId?.toString() === workspaceId.toString() ? data.markers ?? none : none;
};
