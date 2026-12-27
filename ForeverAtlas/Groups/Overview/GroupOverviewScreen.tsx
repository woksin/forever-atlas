// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import type { ReactNode } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Guid } from '@cratis/fundamentals';
import { useNow } from '../../Agenda/useNow';
import { AtlasLink } from '../../Design/AtlasLink';
import { QueryState } from '../../Design/QueryState';
import { useRefreshOn } from '../../Design/useRefreshOn';
import { fillTemplate } from '../../Localization/fillTemplate';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { PrivatePageQueryState, usePrivatePageAnswer } from '../../Workspaces/PrivatePages/usePrivatePageAnswer';
import { usePrivatePagesChangeToken } from '../../Workspaces/PrivatePages/usePrivatePagesChangeToken';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { ForItem } from '../Council/Board/CouncilBoard';
import { ForNightPicker } from '../NightPicker/Listing/Listing';
import { formatNight } from '../NightPicker/nightSentences';
import { SplitsInWorkspace } from '../Splits/Statement/SplitQueries';
import { ForSupplyDrives } from '../SupplyDrives/Listing/Listing';
import { nightSummary, openSplitCount, profileSummary, supplySummary, type NightSummary, type SupplySummary } from './groupOverview';
import { groupOverviewText } from './groupOverviewText';
import '../../Agenda/agenda.css';
import './GroupOverviewScreen.css';

/** The empty raid the council page starts with; no item is chosen here. */
const noRaid = Guid.parse('00000000-0000-0000-0000-000000000000');

interface RowProps {
    workspaceId: Guid;
    changeToken?: string;
}

/** A failed answer still holds Arc's default value, which must not be read as an empty group. */
const answered = <T,>(result: { isReady: boolean; isAuthorized: boolean; isSuccess: boolean; data: T }): T | undefined =>
    result.isReady && result.isAuthorized && result.isSuccess ? result.data : undefined;

const OverviewRow = ({ title, link, to, children }: { title: string; link: string; to: string; children: ReactNode }) =>
    <Surface className='agenda-panel'>
        <h2 className='agenda-heading'>{title}</h2>
        {children}
        <AtlasLink to={to} className='agenda-start'>{link}</AtlasLink>
    </Surface>;

const Sentence = ({ children }: { children: ReactNode }) => <p className='agenda-text agenda-wrap'>{children}</p>;

/** Also says that the group has no members, in place of this row and the profile row. */
const NightRow = ({ workspaceId, changeToken }: RowProps) => {
    const text = useTranslation(groupOverviewText);
    const { locale } = useMessageFormat();
    const now = useNow();
    const request = { workspaceId };
    const [current, refresh] = ForNightPicker.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId));
    const reread = () => refresh(request);
    useRefreshOn(changeToken, () => { void reread(); }, true);
    const page = answered(result);
    if (page?.members.length === 0 && !rereadFailed) return <Surface className='agenda-panel'>
        <p className='agenda-text'>{text.noMembers}{' '}
            <AtlasLink to={`/groups/members?workspace=${workspaceId}`}>{text.membersLink}</AtlasLink></p>
    </Surface>;
    const sentence = (summary: NightSummary) => {
        if (summary.kind !== 'chosen') return summary.kind === 'open' ? text.nightOpen : text.nightNone;
        const chosen = fillTemplate(text.nightChosen, { night: formatNight(summary.night, locale) });
        return chosen.charAt(0).toLocaleUpperCase(locale) + chosen.slice(1);
    };
    return <OverviewRow title={text.night} link={text.nightLink} to={`/groups/pick-a-night?workspace=${workspaceId}`}>
        <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={reread} hasData={!!page}>
            {page && <Sentence>{sentence(nightSummary(page.polls, now))}</Sentence>}
        </PrivatePageQueryState>
    </OverviewRow>;
};

const SupplyRow = ({ workspaceId, changeToken }: RowProps) => {
    const text = useTranslation(groupOverviewText);
    const request = { workspaceId };
    const [current, refresh] = ForSupplyDrives.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId));
    const reread = () => refresh(request);
    useRefreshOn(changeToken, () => { void reread(); }, true);
    const page = answered(result);
    const sentence = (summary: SupplySummary) => {
        switch (summary.kind) {
            case 'open': return fillTemplate(summary.count === 1 ? text.suppliesOpenOne : text.suppliesOpen, { name: summary.name, count: summary.count });
            case 'covered': return fillTemplate(text.suppliesCovered, { name: summary.name });
            case 'empty': return fillTemplate(text.suppliesEmpty, { name: summary.name });
            case 'none': return text.suppliesNone;
        }
    };
    return <OverviewRow title={text.supplies} link={text.suppliesLink} to={`/groups/supply-drive?workspace=${workspaceId}`}>
        <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={reread} hasData={!!page}>
            {page && <Sentence>{sentence(supplySummary(page.drives))}</Sentence>}
        </PrivatePageQueryState>
    </OverviewRow>;
};

/** Hidden for a group without members; the night row says so. */
const ProfileRow = ({ workspaceId, changeToken }: RowProps) => {
    const text = useTranslation(groupOverviewText);
    const now = useNow();
    const request = { workspaceId, itemId: 0, raidId: noRaid };
    const [current, refresh] = ForItem.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId), 0, String(noRaid));
    const reread = () => refresh(request);
    useRefreshOn(changeToken, () => { void reread(); }, true);
    const board = answered(result);
    if (board?.members.length === 0 && !rereadFailed) return null;
    const summary = board && profileSummary(board, now);
    return <OverviewRow title={text.profiles} link={text.profilesLink} to={`/groups/council?workspace=${workspaceId}`}>
        <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={reread} hasData={!!board}>
            {summary && <Sentence>{fillTemplate(text.profilesReady, summary)}</Sentence>}
        </PrivatePageQueryState>
    </OverviewRow>;
};

const SplitRow = ({ workspaceId, changeToken }: RowProps) => {
    const text = useTranslation(groupOverviewText);
    const request = { workspaceId };
    const [current, refresh] = SplitsInWorkspace.use(request);
    const { answer: result, rereadFailed } = usePrivatePageAnswer(current, String(workspaceId));
    const reread = () => refresh(request);
    useRefreshOn(changeToken, () => { void reread(); }, true);
    const rows = answered(result);
    const sentence = (count: number) => count === 0 ? text.splitsNone : fillTemplate(count === 1 ? text.splitsOpenOne : text.splitsOpen, { count });
    return <OverviewRow title={text.splits} link={text.splitsLink} to={`/groups/splits?workspace=${workspaceId}`}>
        <PrivatePageQueryState {...result} rereadFailed={rereadFailed} retry={reread} hasData={!!rows}>
            {rows && <Sentence>{sentence(openSplitCount(rows))}</Sentence>}
        </PrivatePageQueryState>
    </OverviewRow>;
};

const OverviewWorkspace = ({ workspaceId }: { workspaceId: Guid }) => {
    const changeToken = usePrivatePagesChangeToken(workspaceId);
    const props = { workspaceId, changeToken };
    return <>
        <NightRow {...props} />
        <SupplyRow {...props} />
        <ProfileRow {...props} />
        <SplitRow {...props} />
    </>;
};

export const GroupOverviewScreen = () => {
    const text = useTranslation(groupOverviewText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return <div className='group-overview agenda-stack agenda-stack--loose'>
        <h1 className='agenda-title'>{text.title}</h1>
        {selected && !selected.isDemo ? <OverviewWorkspace key={selected.id.toString()} workspaceId={Guid.parse(selected.id.toString())} /> :
            <QueryState isReady isPerforming={isLoading} hasData={false} isAuthorized isSuccess={!isFailed} isEmpty emptyMessage={text.workspace}>{null}</QueryState>}
    </div>;
};
