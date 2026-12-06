// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Alert, Chip, Paper, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { UpcomingResets } from './Upcoming';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { ResetCadence } from '../ResetCadence';
import { formatInstant } from '../../../Farming/money';
import { formatUntil } from '../../agendaItems';
import { agendaText } from '../../agendaText';
import { CardTable } from '../../../Design/CardTable';

/**
 * Recurring regional resets. The schedule is a placeholder, so every row carries a "verify" marker.
 * All configured regions are shown, with the workspace’s observed regions first.
 */
export const RegionalResets = ({ regions, now }: { regions: string[]; now: Date }) => {
    const [result, refresh] = UpcomingResets.use();
    const { resets: text, until } = useTranslation(agendaText);
    const locale = useLocale()?.formatLocale ?? 'en';
    const isKnown = (region: string) => regions.includes(region);
    const known = result.data.filter(reset => isKnown(reset.region.toString()));
    const shown = [...known, ...result.data.filter(reset => !isKnown(reset.region.toString()))];
    const passed = result.data.filter(reset => reset.nextAt && new Date(reset.nextAt) <= now)
        .map(reset => `${reset.region}:${reset.key}:${reset.nextAt}`).join(',');
    useRefreshOn(passed, () => { if (passed) void refresh(); });

    return (
        <Paper variant='outlined' component='section' aria-labelledby='resets-title' sx={{ p: { xs: 1.5, sm: 2 }, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='resets-title' variant='h2' component='h2'>{text.title}</Typography>
            <Alert severity='warning'>{text.verify}</Alert>
            {known.length === 0 && result.hasData && <Typography variant='body2' color='text.secondary'>{text.noRegion}</Typography>}
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
                <TableContainer>
                    <CardTable size='small' aria-label={text.title} sx={{ minWidth: { sm: 640 }, '& td:first-of-type, & th:first-of-type': { position: { sm: 'sticky' }, left: 0, zIndex: 1, bgcolor: 'background.paper' } }}>
                        <TableHead>
                            <TableRow>{[text.columns.region, text.columns.reset, text.columns.next, text.columns.in, text.columns.rule, text.columns.status].map(h => <TableCell key={h}>{h}</TableCell>)}</TableRow>
                        </TableHead>
                        <TableBody>
                            {shown.map(reset => (
                                <TableRow key={`${reset.region}:${reset.key}`}>
                                    <TableCell>{reset.region.toString()}</TableCell>
                                    <TableCell>{reset.cadence === ResetCadence.daily ? text.daily : text.weekly}</TableCell>
                                    <TableCell>{formatInstant(reset.nextAt, until.unknown, locale)}</TableCell>
                                    <TableCell>{reset.nextAt ? formatUntil(new Date(reset.nextAt), now, until) : until.unknown}</TableCell>
                                    <TableCell>{reset.rule}</TableCell>
                                    <TableCell><Chip size='small' variant='outlined' color={reset.isVerified ? 'success' : 'warning'} label={reset.isVerified ? text.verified : text.verifyChip} /></TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </CardTable>
                </TableContainer>
            </QueryState>
        </Paper>
    );
};
