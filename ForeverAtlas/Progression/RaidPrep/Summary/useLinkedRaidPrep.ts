// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useMemo } from 'react';
import { Guid } from '@cratis/fundamentals';
import { LinkedRaidPrepInWorkspace } from './Summary';

/** Supplemental to both Agenda and Today: a pending or unavailable result must not block either surface. */
export const useLinkedRaidPrep = (workspaceId: Guid) => {
    const [result] = LinkedRaidPrepInWorkspace.use({ workspaceId });
    return useMemo(() => result.isSuccess && result.hasData
        ? result.data.filter(summary => summary.workspaceId.toString() === workspaceId.toString())
        : [], [result.isSuccess, result.hasData, result.data, workspaceId]);
};
