// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { EvidenceAgeContext } from '../../Design/EvidenceAgeContext';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { EvidenceAgeLimitsInWorkspace } from './Preferences/Preferences';

export const EvidenceAgeProvider = ({ children }: { children: ReactNode }) => {
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id;
    const [result] = EvidenceAgeLimitsInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId } : undefined);
    const stored = workspaceId && result.isSuccess && result.data.find(row => row.id.toString() === workspaceId.toString());
    return <EvidenceAgeContext.Provider value={stored ? stored.limits : undefined}>{children}</EvidenceAgeContext.Provider>;
};
