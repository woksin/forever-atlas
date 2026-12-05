// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { useRevealLinkedRow } from '../../../Design/useRevealLinkedRow';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Chip, Paper, Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Typography } from '@mui/material';
import { RankingForWorkspace } from './Ranking';
import { FarmRankingConfidence } from '../FarmRankingConfidence';
import { QueryState } from '../../../Design/QueryState';
import { formatRate } from '../../money';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { farmingText } from '../../farmingText';
import { panelPadding, scrollTableSx } from '../../../Design/responsive';
import type { BuildMarker } from '../../../Accounts/Import/BuildMarkers/BuildMarkers';
import { BuildMarkerNotes } from '../../../Accounts/Import/BuildMarkers/BuildMarkerNotes';

const confidence: Record<FarmRankingConfidence, { key: 'priorOnly' | 'experimental' | 'low' | 'moderate'; color: 'default' | 'warning' | 'info' | 'success' }> = {
    [FarmRankingConfidence.priorOnly]: { key: 'priorOnly', color: 'default' },
    [FarmRankingConfidence.experimental]: { key: 'experimental', color: 'warning' },
    [FarmRankingConfidence.low]: { key: 'low', color: 'info' },
    [FarmRankingConfidence.moderate]: { key: 'moderate', color: 'success' },
};

/** Live route ranking: catalog benchmark as the prior, the workspace's own sessions as evidence. */
export const RouteRanking = ({ workspaceId, markers }: { workspaceId: string; markers: readonly BuildMarker[] }) => {
    const [params] = useSearchParams();
    const routeId = params.get('route');
    const reveal = useRevealLinkedRow();
    const [result] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const { common, routes } = useTranslation(farmingText);
    const locale = useLocale()?.formatLocale;

    return (
        <Paper variant='outlined' component='section' aria-labelledby='route-ranking-title' sx={{ p: panelPadding, display: 'flex', flexDirection: 'column', gap: 1 }}>
            <Typography id='route-ranking-title' variant='h2' component='h2'>{routes.title}</Typography>
            <Typography variant='body2' color='text.secondary'>
                {routes.intro}
            </Typography>
            <QueryState isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={routes.empty}>
                <TableContainer>
                    <Table size='small' aria-label={routes.title} sx={scrollTableSx}>
                        <TableHead>
                            <TableRow>
                                {routes.columns.map(h => <TableCell key={h}>{h}</TableCell>)}
                            </TableRow>
                        </TableHead>
                        <TableBody>
                            {result.data.map(route => {
                                const linked = route.routeId.toString() === routeId;
                                return <TableRow key={route.routeId.toString()} selected={linked} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}>
                                    <TableCell component='th' scope='row'>{route.rank}</TableCell>
                                    <TableCell>
                                        {route.name}
                                        <Typography variant='caption' color='text.secondary' component='div'>
                                            {fillTemplate(routes.detail, { activity: route.activity, area: route.area, minutes: route.estimatedMinutes, level: route.requiredLevel ? fillTemplate(routes.level, { level: route.requiredLevel }) : '' })}
                                        </Typography>
                                        <Typography variant='caption' color='text.secondary' component='div'>{route.risks}</Typography>
                                    </TableCell>
                                    <TableCell>
                                        {formatRate(route.estimateCopperPerHour, common.unknown, locale)}
                                        {route.rateWindowStart && route.rateWindowEnd && <BuildMarkerNotes markers={markers}
                                            from={new Date(route.rateWindowStart).getTime()} through={new Date(route.rateWindowEnd).getTime()} />}
                                    </TableCell>
                                    <TableCell><Chip size='small' variant='outlined' color={confidence[route.confidence].color} label={routes.confidence[confidence[route.confidence].key]} /></TableCell>
                                    <TableCell>
                                        {route.measuredSessions}
                                        {route.sessionsWithUnpricedLoot > 0 && <Typography variant='caption' color='text.secondary' component='div'>{route.sessionsWithUnpricedLoot} with unpriced loot</Typography>}
                                    </TableCell>
                                    <TableCell>{route.measuredSessions > 0 ? formatRate(route.measuredMedianCopperPerHour, common.unknown, locale) : '—'}</TableCell>
                                    <TableCell>{route.measuredSessions >= 3 ? `${formatRate(route.measuredLowCopperPerHour, common.unknown, locale)} / ${formatRate(route.measuredBestCopperPerHour, common.unknown, locale)}` : routes.needsSessions}</TableCell>
                                    <TableCell>{route.measuredSessions > 0 ? formatRate(route.realizedMedianCopperPerHour, common.unknown, locale) : '—'}</TableCell>
                                    <TableCell>
                                        {formatRate(route.priorCopperPerHour, common.unknown, locale)}
                                        <Typography variant='caption' color='text.secondary' component='div'>{route.priorSource}</Typography>
                                    </TableCell>
                                    <TableCell>{route.lastMeasuredAt ? formatRelative(route.lastMeasuredAt, undefined, locale) : common.never}</TableCell>
                                </TableRow>;
                            })}
                        </TableBody>
                    </Table>
                </TableContainer>
            </QueryState>
        </Paper>
    );
};
