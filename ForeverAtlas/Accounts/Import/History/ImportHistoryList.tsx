// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ImportHistory } from './History';
import { QueryState } from '../../../Design/QueryState';

export const ImportHistoryList = ({ workspaceId }: { workspaceId?: string }) => {
    const [result] = ImportHistory.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    return (
        <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage='No imports yet.'>
            <TableContainer component={Paper} variant='outlined'>
                <Table size='small' aria-label='Import history'>
                    <TableHead><TableRow>{['Source', 'Exported', 'Imported', 'Characters', ''].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow></TableHead>
                    <TableBody>
                        {result.data.map(b => (
                            <TableRow key={b.id.toString()}>
                                <TableCell>{b.sourceName} {b.sourceVersion}</TableCell>
                                <TableCell>{new Date(b.exportedAt).toLocaleString()}</TableCell>
                                <TableCell>{new Date(b.importedAt).toLocaleString()}</TableCell>
                                <TableCell>{b.characterCount}</TableCell>
                                <TableCell>{b.isDemo && <Chip size='small' color='warning' label='DEMO DATA' />}</TableCell>
                            </TableRow>
                        ))}
                    </TableBody>
                </Table>
            </TableContainer>
        </QueryState>
    );
};
