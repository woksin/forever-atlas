import type { Guid } from '@cratis/fundamentals';
import { LevelingTargetsInWorkspace } from './Targets';

export type { LevelingTargetOutlook } from './Targets';

export const useTargetOutlooks = (workspaceId: Guid) => {
    const [result] = LevelingTargetsInWorkspace.use({ workspaceId });
    return result;
};
