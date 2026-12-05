// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { Alert, Button, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { useEffect, useRef } from 'react';
import { Link as RouterLink, useLocation } from 'react-router-dom';
import { PvpWeeklyResetWindows } from '../../../Agenda/Resets/Upcoming/Upcoming';
import { useNow } from '../../../Agenda/useNow';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { PvpProgressInWorkspace } from './Overview';
import { PvpProgressTableRow } from './PvpProgressTableRow';
import { pvpText } from '../pvpText';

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

    return <Paper ref={panel} variant='outlined' component='section' aria-labelledby={heading} sx={{ p: 2, display: 'grid', gap: 1, minWidth: 0 }}>
        <Typography id={heading} variant='h2' component='h2'>{agenda ? text.agendaTitle : text.title}</Typography>
        <Alert severity='warning'>{text.caution}</Alert>
        <Button sx={{ justifySelf: 'start' }} component={RouterLink} to={agenda ? progressionLink : `/agenda?workspace=${workspaceId}#pvp-weekly`}>
            {agenda ? text.openProgression : text.openAgenda}
        </Button>
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
            isEmpty={rows.length === 0} emptyMessage={text.empty}>
            <TableContainer tabIndex={0} aria-labelledby={heading}>
                <CardTable size='small'>
                    <TableHead><TableRow>{columns.map(column => <TableCell key={column} scope='col'>{column}</TableCell>)}</TableRow></TableHead>
                    <TableBody>{rows.map(row => {
                        const id = row.id.toString();
                        const highlighted = !agenda && id === characterId;
                        return <PvpProgressTableRow key={id} row={row} regional={resets.data.find(reset => reset.region.toString() === row.region.toString())}
                            now={now} rowRef={highlighted ? focusedRow : undefined} link={agenda ? `${progressionLink}&character=${id}` : undefined} />;
                    })}</TableBody>
                </CardTable>
            </TableContainer>
        </QueryState>
    </Paper>;
};
