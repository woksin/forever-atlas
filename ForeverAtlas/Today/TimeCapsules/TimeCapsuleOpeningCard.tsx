import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../Design/AtlasLink';
import { Panel } from '../../Design/Planning';
import { timeCapsuleText } from '../../Recap/TimeCapsules/timeCapsuleText';
import { RecentTimeCapsuleOpening } from './TimeCapsuleOpening';

export const TimeCapsuleOpeningCard = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(timeCapsuleText);
    const [result] = RecentTimeCapsuleOpening.use({ workspaceId });
    if (!result.isSuccess || !result.isAuthorized || !result.data?.hasRecentOpening) return null;

    return <Panel title={text.today}>
        <AtlasLink to={`/recap?workspace=${workspaceId}#time-capsules`}>{text.goToCapsules}</AtlasLink>
    </Panel>;
};
