// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Surface } from '@cratis/components/Common';
import { Message } from '@cratis/components/Display';
import { useEffect, useRef } from 'react';
import { useLocation } from 'react-router-dom';
import { PvpWeeklyResetWindows } from '../../../Agenda/Resets/Upcoming/Upcoming';
import { useNow } from '../../../Agenda/useNow';
import { AtlasLinkButton } from '../../../Design/AtlasLink';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { PvpProgressInWorkspace } from './Overview';
import { PvpProgressTableRow } from './PvpProgressTableRow';
import { pvpText } from '../pvpText';
import './PvpProgress.css';

interface PvpProgressPanelProps {
    workspaceId: Guid;
    agenda?: boolean;
    characterId?: string;
}

export const PvpProgressPanel = ({ workspaceId, agenda = false, characterId }: PvpProgressPanelProps) => {
    const now = useNow();
    const { hash } = useLocation();
    const panel = useRef<HTMLElement>(null);
    const focusedRow = useRef<HTMLTableRowElement>(null);
    const [result] = PvpProgressInWorkspace.use({ workspaceId });
    const [resets] = PvpWeeklyResetWindows.use();
    const text = useTranslation(pvpText);
    const columns = [text.character, ...(agenda ? [] : [text.rank, text.honor, text.rankPoints]), text.weeklyHonor, text.weeklyRankPoints,
        ...(agenda ? [] : [text.nextRank]), text.weeklyCap, text.reset, text.evidence];
    const rows = agenda ? result.data.filter(row => row.evidence != null) : result.data;
    const progressionLink = `/progression?workspace=${workspaceId}&tab=pvp`;
    const heading = agenda ? 'pvp-weekly' : 'pvp-progress';
    const hasFocusedRow = !agenda && rows.some(row => row.id.toString() === characterId);

    useEffect(() => {
        if (hash === `#${heading}`) panel.current?.scrollIntoView({ block: 'start' });
    }, [hash, heading]);
    useEffect(() => {
        if (hasFocusedRow) focusedRow.current?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    }, [characterId, hasFocusedRow]);

    return <Surface ref={panel} as='section' className='pvp-progress' aria-labelledby={heading}>
        <h2 id={heading} className='pvp-progress__heading'>{agenda ? text.agendaTitle : text.title}</h2>
        <div role='alert'><Message severity='warn' text={text.caution} live={false} /></div>
        <AtlasLinkButton className='pvp-progress__action' to={agenda ? progressionLink : `/agenda/events?workspace=${workspaceId}#pvp-weekly`}>
            {agenda ? text.openProgression : text.openAgenda}
        </AtlasLinkButton>
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={rows.length === 0} emptyMessage={text.empty}>
            <NativeCardTable aria-labelledby={heading}>
                <thead><tr>{columns.map(column => <th key={column} scope='col'>{column}</th>)}</tr></thead>
                <tbody>{rows.map(row => {
                    const id = row.id.toString();
                    const highlighted = !agenda && id === characterId;
                    return <PvpProgressTableRow key={id} row={row} regional={resets.data.find(reset => reset.region.toString() === row.region.toString())}
                        now={now} rowRef={highlighted ? focusedRow : undefined} link={agenda ? `${progressionLink}&character=${id}` : undefined} />;
                })}</tbody>
            </NativeCardTable>
        </QueryState>
    </Surface>;
};
