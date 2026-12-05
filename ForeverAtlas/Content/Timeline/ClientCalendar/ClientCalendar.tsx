// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Box, Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { ClientObservationsInWorkspace } from '../../../Accounts/Import/ClientObservations/Listing';
import { QueryState } from '../../../Design/QueryState';
import { scrollTableSx } from '../../../Design/responsive';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { contentText } from '../../contentText';

/** Client sightings appear on the timeline, but never enter the verified-fact or forecast pipelines. */
export const ClientCalendar = () => {
    const { calendar: text, format } = useTranslation(contentText);
    const { selected } = useSelectedWorkspace();
    const [result] = ClientObservationsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const rows = result.data?.[0]?.calendar ?? [];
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
                                <TableCell>{text.event}</TableCell>
                                <TableCell>{text.observation}</TableCell>
                                <TableCell>{text.reportedEnd}</TableCell>
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {rows.map(row => (
                                <TableRow key={JSON.stringify([row.kind, row.title, row.observedAt, row.reportedEndAt])}>
                                    <TableCell component='th' scope='row'>
                                        {row.title} · {row.kind === 'holiday' ? text.holiday : text.world}
                                    </TableCell>
                                    <TableCell>
                                        {fillTemplate(text.reportedActive, { date: new Date(row.observedAt).toISOString().slice(0, 10) })}{' '}
                                        <Chip size='small' variant='outlined' label={text.unverified} />
                                    </TableCell>
                                    <TableCell>{format.dateTime(row.reportedEndAt)}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Box>
    );
};
