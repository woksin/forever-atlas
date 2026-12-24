// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../Design/AtlasLink';
import { PvpProgressPanel } from '../../Progression/Pvp/Overview/PvpProgressPanel';
import { RaidPrepDownload } from '../../Progression/RaidPrep/Export/RaidPrepDownload';
import { hasDirectLoopbackSession, hasHostCodeSession } from '../../Security/localSession';
import { agendaText } from '../agendaText';
import { dungeonPartyPath } from '../DungeonParty/Planning/DungeonPartyPage';
import { dungeonPartyText } from '../DungeonParty/Planning/dungeonPartyText';
import { PrepWindowsPanel } from '../EventPrep/PrepWindowsPanel';
import { LentAndOwedPanel } from '../LentAndOwed/LentAndOwedPanel';
import { AgendaSectionPage } from '../Navigation/AgendaSectionPage';
import { PvpBonusWeekNotePanel } from '../Pvp/NoteSetting/PvpBonusWeekNotePanel';
import { RunRosterPanel } from '../RunRoster/RunRosterPanel';
import { useNow } from '../useNow';

const Events = ({ workspaceId, isDemo }: { workspaceId: string; isDemo: boolean }) => {
    const id = Guid.parse(workspaceId);
    const { title: dungeonPartyTitle } = useTranslation(dungeonPartyText);
    const now = useNow();

    return (
        <>
            <AtlasLink to={`${dungeonPartyPath}?workspace=${workspaceId}`} className='agenda-start'>{dungeonPartyTitle}</AtlasLink>
            {!isDemo && <PrepWindowsPanel workspaceId={id} now={now} />}
            {!isDemo && (hasDirectLoopbackSession() || hasHostCodeSession()) && <>
                <LentAndOwedPanel workspaceId={id} now={now} />
                <RunRosterPanel key={String(id)} workspaceId={id} now={now} />
            </>}
            <RaidPrepDownload workspaceId={workspaceId} />
            {!isDemo && <>
                <PvpProgressPanel workspaceId={id} agenda />
                <PvpBonusWeekNotePanel workspaceId={id} />
            </>}
        </>
    );
};

export const EventsPage = () => {
    const { sections } = useTranslation(agendaText);
    return (
        <AgendaSectionPage section='events' title={sections.events}>
            {(workspaceId, isDemo) => <Events key={workspaceId} workspaceId={workspaceId} isDemo={isDemo} />}
        </AgendaSectionPage>
    );
};
