// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useSearchParams } from 'react-router-dom';
import { useRevealLinkedRow } from '../../../Design/useRevealLinkedRow';
import { useLocale, useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Tag, type TagSeverity } from '@cratis/components/Display';
import { RowWindowFooter, useRowWindow } from '../../../Design/RowWindow';
import { RankingForWorkspace } from './Ranking';
import { formatRoutePace } from './routePace';
import { FarmRankingConfidence } from '../FarmRankingConfidence';
import { QueryState } from '../../../Design/QueryState';
import { formatRate } from '../../money';
import { formatRelative } from '../../../Design/format';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useAdviceNoteAsWritten } from '../../../Today/Advice/useAdviceNote';
import { farmingText } from '../../farmingText';
import { FarmingTable } from '../../FarmingTable';
import type { BuildMarker } from '../../../Accounts/Import/BuildMarkers/BuildMarkers';
import { BuildMarkerNotes } from '../../../Accounts/Import/BuildMarkers/BuildMarkerNotes';
import '../routes.css';

const confidence: Record<FarmRankingConfidence, { key: 'priorOnly' | 'experimental' | 'low' | 'moderate'; color: TagSeverity }> = {
    [FarmRankingConfidence.priorOnly]: { key: 'priorOnly', color: 'secondary' },
    [FarmRankingConfidence.experimental]: { key: 'experimental', color: 'warn' },
    [FarmRankingConfidence.low]: { key: 'low', color: 'info' },
    [FarmRankingConfidence.moderate]: { key: 'moderate', color: 'success' },
};

/** Live route ranking: catalog benchmark as the prior, the workspace's own sessions as evidence. */
export const RouteRanking = ({ workspaceId, markers }: { workspaceId: string; markers: readonly BuildMarker[] }) => {
    const [params] = useSearchParams();
    const routeId = params.get('route');
    const reveal = useRevealLinkedRow();
    const [result] = RankingForWorkspace.use({ workspaceId: workspaceId as never });
    const messages = useTranslation(farmingText);
    const note = useAdviceNoteAsWritten();
    const { common, routes, sessionList } = messages;
    const linkedIndex = result.data.findIndex(route => route.routeId.toString() === routeId);
    const rows = useRowWindow(result.data, Math.max(3, linkedIndex + 1), routeId ?? '');
    const locale = useLocale()?.formatLocale;

    return (
        <Surface as='section' aria-labelledby='route-ranking-title' className='farm-routes__ranking'>
            <h2 id='route-ranking-title' className='farm-routes__title'>{routes.title}</h2>
            <p className='farm-routes__body farm-routes__body--muted'>
                {routes.intro}
            </p>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={routes.empty}>
                <>
                    <FarmingTable label={routes.title} layout='brief' className='farm-routes__table'>
                        <thead>
                            <tr>
                                {routes.columns.map(h => <th key={h} scope='col'>{h}</th>)}
                            </tr>
                        </thead>
                        <tbody>
                            {rows.shown.map(route => {
                                const linked = route.routeId.toString() === routeId;
                                const context = <>
                                    <div className='farm-routes__caption'>
                                        {fillTemplate(routes.detail, { activity: route.activity, area: route.area, minutes: route.estimatedMinutes, level: route.requiredLevel ? fillTemplate(routes.level, { level: route.requiredLevel }) : '' })}
                                    </div>
                                    <div className='farm-routes__caption'>{route.riskNote ? note(route.riskNote) : route.risks}</div>
                                </>;
                                const pace = <>
                                    <div className='farm-routes__caption'>{formatRoutePace(route.paceRange, messages, locale)}</div>
                                    {route.rateWindowStart && route.rateWindowEnd && <BuildMarkerNotes markers={markers}
                                        from={new Date(route.rateWindowStart).getTime()} through={new Date(route.rateWindowEnd).getTime()} />}
                                </>;
                                const basis = [
                                    <>{route.measuredSessions}{route.sessionsWithUnpricedLoot > 0 && <div className='farm-routes__caption'>
                                        {fillTemplate(sessionList.unpriced, { count: route.sessionsWithUnpricedLoot })}
                                    </div>}</>,
                                    route.measuredSessions > 0 ? formatRate(route.measuredMedianCopperPerHour, common.unknown, locale) : '—',
                                    route.measuredSessions >= 3 ? `${formatRate(route.measuredLowCopperPerHour, common.unknown, locale)} / ${formatRate(route.measuredBestCopperPerHour, common.unknown, locale)}` : routes.needsSessions,
                                    route.measuredSessions > 0 ? formatRate(route.realizedMedianCopperPerHour, common.unknown, locale) : '—',
                                    <>{formatRate(route.priorCopperPerHour, common.unknown, locale)}
                                        <div className='farm-routes__caption'>{route.priorSource}</div></>,
                                    route.lastMeasuredAt ? formatRelative(route.lastMeasuredAt, undefined, locale) : common.never,
                                ];
                                return <tr key={route.routeId.toString()} className={linked ? 'farming-table__row--selected' : undefined} tabIndex={linked ? -1 : undefined} ref={linked ? reveal : undefined}>
                                    <td className='farm-routes__desktop'>{route.rank}</td>
                                    <th scope='row'>
                                        <span className='farm-routes__mobile'>{route.rank}. </span>{route.name}
                                        <div className='farm-routes__desktop'>{context}</div>
                                    </th>
                                    <td>
                                        {formatRate(route.estimateCopperPerHour, common.unknown, locale)}
                                        <div className='farm-routes__desktop'>{pace}</div>
                                    </td>
                                    <td><Tag severity={confidence[route.confidence].color} value={routes.confidence[confidence[route.confidence].key]} /></td>
                                    {basis.slice(0, -1).map((value, index) => <td key={routes.columns[index + 4]} className='farm-routes__desktop'>{value}</td>)}
                                    <td className='farm-routes__details'>
                                        <span className='farm-routes__desktop'>{basis[basis.length - 1]}</span>
                                        <details className='farm-routes__mobile'>
                                            <summary>{sessionList.details}</summary>
                                            {context}
                                            {pace}
                                            <dl>
                                                {basis.map((value, index) => <div key={routes.columns[index + 4]}>
                                                    <dt>{routes.columns[index + 4]}</dt>
                                                    <dd>{value}</dd>
                                                </div>)}
                                            </dl>
                                        </details>
                                    </td>
                                </tr>;
                            })}
                        </tbody>
                    </FarmingTable>
                    <RowWindowFooter rows={rows} />
                </>
            </QueryState>
        </Surface>
    );
};
