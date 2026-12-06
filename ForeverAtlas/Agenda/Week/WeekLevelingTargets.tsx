import { LevelingTargetsTable, type TargetClock } from '../../Progression/Leveling/Targets/index';
import type { Guid } from '@cratis/fundamentals';

export const WeekLevelingTargets = ({ workspaceId, ...clock }: TargetClock & { workspaceId: Guid }) =>
    <LevelingTargetsTable workspaceId={workspaceId} clock={clock} />;
