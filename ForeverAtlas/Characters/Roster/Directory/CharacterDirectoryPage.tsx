// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useNavigate } from 'react-router-dom';
import { Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import { CharactersInWorkspace } from './Directory';
import { SectionCompleteness } from '../../../Accounts/Import/SectionCompleteness';
import { QueryState } from '../../../Design/QueryState';
import { formatRelative, isStale } from '../../../Design/format';

export interface CharacterDirectoryPageProps {
    workspaceId?: string;
}

/** Live character list: the observable query pushes updates without a refresh. */
export const CharacterDirectory = ({ workspaceId }: CharacterDirectoryPageProps) => {
    const navigate = useNavigate();
    const [result] = CharactersInWorkspace.when(!!workspaceId).use(workspaceId ? { workspaceId: workspaceId as never } : undefined);

    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage='No characters yet. Load the demo workspace or import SavedVariables from Settings.'>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Characters'>
                    <TableHead>
                        <TableRow>
                            {['Name', 'Class', 'Level', 'Faction', 'Region / ruleset', 'Last observed', 'Bank', 'Stale'].map(h => <TableCell key={h}>{h}</TableCell>)}
                        </TableRow>
                    </TableHead>
                    <TableBody>
                        {result.data.map(c => (
                            <TableRow key={c.id.toString()} hover tabIndex={0} sx={{ cursor: 'pointer' }} onClick={() => navigate(`/characters/${c.id}`)} onKeyDown={e => { if (e.key === 'Enter') navigate(`/characters/${c.id}`); }}>
                                <TableCell>{c.name}</TableCell>
                                <TableCell>{c.class ?? 'Unknown'}</TableCell>
                                <TableCell>{c.level ?? 'Unknown'}</TableCell>
                                <TableCell>{c.faction ?? 'Unknown'}</TableCell>
                                <TableCell>{c.region} · {c.ruleset}</TableCell>
                                <TableCell>{formatRelative(c.lastObservedAt)}</TableCell>
                                <TableCell>{c.bankCompleteness === SectionCompleteness.unknown ? <Chip size='small' variant='outlined' label='Unknown' /> : <Chip size='small' color='success' label='Known' />}</TableCell>
                                <TableCell>{isStale(c.lastObservedAt) ? <Chip size='small' color='warning' label='Stale' /> : '—'}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
        </QueryState>
    );
};
