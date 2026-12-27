// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { AtlasLink } from '../../Design/AtlasLink';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { usePrivatePagesChangeToken } from '../../Workspaces/PrivatePages/usePrivatePagesChangeToken';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ForNightPicker } from './Listing/Listing';
import { nightPickerText } from './nightPickerText';
import { ProposeNightsForm } from './ProposeNightsForm';
import { RaidNightPollCard } from './RaidNightPollCard';
import '../../Agenda/agenda.css';
import '../groups.css';

const maximumPolls = 50;

const NightPickerWorkspace = ({ workspaceId }: { workspaceId: Guid }) => {
    const text = useTranslation(nightPickerText);
    const request = { workspaceId };
    const [current, refresh] = ForNightPicker.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId));
    const reread = () => refresh(request);
    useRefreshOn(usePrivatePagesChangeToken(workspaceId), () => { void reread(); }, true);
    const page = result.isReady && result.hasData ? result.data : undefined;
    return <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={reread} hasData={result.hasData} isEmpty={!page}
        emptyMessage={text.workspace}>{page && <>
            {page.members.length === 0 && <p className='agenda-text'>{text.noMembers}{' '}
                <AtlasLink to={`/groups/members?workspace=${workspaceId}`}>{text.addMembers}</AtlasLink></p>}
            {page.polls.length === 0 && <p className='agenda-text'>{text.empty}</p>}
            {page.polls.map(poll => <RaidNightPollCard key={poll.id.toString()} workspaceId={workspaceId} poll={poll}
                members={page.members} refresh={reread} />)}
            {page.polls.length >= maximumPolls
                ? <p className='agenda-text'>{text.full}</p>
                : <ProposeNightsForm workspaceId={workspaceId} refresh={reread} />}
        </>}</PrivatePageQueryState>;
};

export const NightPickerScreen = () => {
    const text = useTranslation(nightPickerText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return <div className='agenda-stack agenda-stack--loose'>
        <h1 className='agenda-title'>{text.title}</h1>
        {selected && !selected.isDemo ? <NightPickerWorkspace key={selected.id.toString()} workspaceId={Guid.parse(selected.id.toString())} /> :
            <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.workspace}>{null}</QueryState>}
    </div>;
};
