// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { UpcomingResets } from './Upcoming';
import { QueryState } from '../../../Design/QueryState';
import { formatInstant } from '../../../Farming/money';
import { formatUntil } from '../../agendaItems';

/**
 * Recurring regional resets. The schedule is a placeholder, so every row carries a "verify" marker.
 * Regions observed on the workspace's characters are listed first; nothing is hidden when none is known.
 */
export const RegionalResets = ({ regions, now }: { regions: string[]; now: Date }) => {
    const [result] = UpcomingResets.use();
    const known = result.data.filter(reset => regions.includes(reset.region.toString()));
    const shown = known.length > 0 ? known : result.data;

    return (
        <Paper variant='outlined' component='section' aria-labelledby='resets-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='resets-title' variant='h2' component='h2'>Regional resets</Typography>
            <Alert severity='warning'>
                Verify in game: this reset schedule is a placeholder and has not been confirmed for this game. Do not plan a lockout around it yet.
            </Alert>
            {known.length === 0 && result.hasData && <Typography variant='body2' color='text.secondary'>No character has a known region with a schedule, so every region is listed.</Typography>}
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage='No reset schedule is configured.'>
                <TableContainer>
                    <Table size='small' aria-label='Regional resets'>
                        <TableHead>
                            <TableRow>{['Region', 'Reset', 'Next (your time)', 'In', 'Rule', 'Status'].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {shown.map(reset => (
                                <TableRow key={`${reset.region}:${reset.key}`}>
                                    <TableCell>{reset.region.toString()}</TableCell>
                                    <TableCell>{reset.label}</TableCell>
                                    <TableCell>{formatInstant(reset.nextAt)}</TableCell>
                                    <TableCell>{reset.nextAt ? formatUntil(new Date(reset.nextAt), now) : 'Unknown'}</TableCell>
                                    <TableCell>{reset.rule}</TableCell>
                                    <TableCell><Chip size='small' variant='outlined' color={reset.isVerified ? 'success' : 'warning'} label={reset.isVerified ? 'Verified' : 'Verify'} /></TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Paper>
    );
};
