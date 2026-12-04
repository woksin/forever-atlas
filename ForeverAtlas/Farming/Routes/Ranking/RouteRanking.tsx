// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { RankingForWorkspace } from './Ranking';
import { FarmRankingConfidence } from '../FarmRankingConfidence';
import { QueryState } from '../../../Design/QueryState';
import { formatRate } from '../../money';
import { formatRelative } from '../../../Design/format';

const confidence: Record<FarmRankingConfidence, { label: string; color: 'default' | 'warning' | 'info' | 'success' }> = {
    [FarmRankingConfidence.priorOnly]: { label: 'Untested benchmark', color: 'default' },
    [FarmRankingConfidence.experimental]: { label: 'Experimental', color: 'warning' },
    [FarmRankingConfidence.low]: { label: 'Low confidence', color: 'info' },
    [FarmRankingConfidence.moderate]: { label: 'Moderate confidence', color: 'success' },
};

/** Live route ranking: catalog benchmark as the prior, the workspace's own sessions as evidence. */
export const RouteRanking = ({ workspaceId }: { workspaceId: string }) => {
    const [result] = RankingForWorkspace.use({ workspaceId: workspaceId as never });

    return (
        <Paper variant='outlined' component='section' aria-labelledby='route-ranking-title' sx={{ p: 2, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='route-ranking-title' variant='h2' component='h2'>Route ranking</Typography>
            <Typography variant='body2' color='text.secondary'>
                The estimate starts at the catalog benchmark and moves towards the median of your own ended sessions of at least
                ten minutes. The benchmark counts as two sessions. Measured rates include estimated unsold loot; the realized
                median counts recorded cash only.
            </Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage='The route catalog is empty.'>
                <TableContainer>
                    <Table size='small' aria-label='Route ranking'>
                        <TableHead>
                            <TableRow>
                                {['#', 'Route', 'Estimate', 'Confidence', 'Your sessions', 'Your median', 'Low / best', 'Realized median', 'Benchmark', 'Last run'].map(h => <TableCell key={h}>{h}</TableCell>)}
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {result.data.map(route => (
                                <TableRow key={route.routeId.toString()}>
                                    <TableCell>{route.rank}</TableCell>
                                    <TableCell>
                                        {route.name}
                                        <Typography variant='caption' color='text.secondary' component='div'>
                                            {route.activity} · {route.area} · about {route.estimatedMinutes} min{route.requiredLevel ? ` · level ${route.requiredLevel}+` : ''}
                                        </Typography>
                                        <Typography variant='caption' color='text.secondary' component='div'>{route.risks}</Typography>
                                    </TableCell>
                                    <TableCell>{formatRate(route.estimateCopperPerHour)}</TableCell>
                                    <TableCell><Chip size='small' variant='outlined' color={confidence[route.confidence].color} label={confidence[route.confidence].label} /></TableCell>
                                    <TableCell>
                                        {route.measuredSessions}
                                        {route.sessionsWithUnpricedLoot > 0 && <Typography variant='caption' color='text.secondary' component='div'>{route.sessionsWithUnpricedLoot} with unpriced loot</Typography>}
                                    </TableCell>
                                    <TableCell>{route.measuredSessions > 0 ? formatRate(route.measuredMedianCopperPerHour) : '—'}</TableCell>
                                    <TableCell>{route.measuredSessions >= 3 ? `${formatRate(route.measuredLowCopperPerHour)} / ${formatRate(route.measuredBestCopperPerHour)}` : 'Needs 3 sessions'}</TableCell>
                                    <TableCell>{route.measuredSessions > 0 ? formatRate(route.realizedMedianCopperPerHour) : '—'}</TableCell>
                                    <TableCell>
                                        {formatRate(route.priorCopperPerHour)}
                                        <Typography variant='caption' color='text.secondary' component='div'>{route.priorSource}</Typography>
                                    </TableCell>
                                    <TableCell>{route.lastMeasuredAt ? formatRelative(route.lastMeasuredAt) : 'Never'}</TableCell>
                                </TableRow>
                            ))}
                        </TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Paper>
    );
};
