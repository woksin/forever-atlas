// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { ClientObservationsInWorkspace } from '../../Accounts/Import/ClientObservations/Listing';
import { QueryState } from '../../Design/QueryState';
import { scrollTableSx } from '../../Design/responsive';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { apiCapabilityText } from './apiCapabilityText';

/** Unverified diagnostic metadata, not a compatibility or collection coverage guarantee. */
export const ApiCapabilityProbe = () => {
    const { format, ...text } = useTranslation(apiCapabilityText);
    const { selected } = useSelectedWorkspace();
    const [result] = ClientObservationsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const rows = result.data?.[0]?.capabilities ?? [];
    const groups: Record<string, string> = text.groups;
    const states: Record<string, string> = text.states;
    if (!selected) return null;

    return (
        <Box component='section' sx={{ display: 'grid', gap: 1 }}>
            <Typography variant='h6' component='h2'>{text.heading}</Typography>
            <Typography color='text.secondary'>{text.note}</Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage={text.empty}>
                <TableContainer component={Paper} variant='outlined'>
                    <Table size='small' aria-label={text.heading} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                <TableCell>{text.group}</TableCell>
                                <TableCell>{text.state}</TableCell>
                                <TableCell>{text.firstSeen}</TableCell>
                                <TableCell>{text.lastSeen}</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {rows.map(row => (
                                <TableRow key={`${row.group}:${row.state}`}>
                                    <TableCell component='th' scope='row'>{groups[row.group] ?? row.group}</TableCell>
                                    <TableCell>{states[row.state] ?? row.state}</TableCell>
                                    <TableCell>{format.dateTime(row.firstSeenAt)}</TableCell>
                                    <TableCell>{format.dateTime(row.lastSeenAt)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Box>
    );
};
