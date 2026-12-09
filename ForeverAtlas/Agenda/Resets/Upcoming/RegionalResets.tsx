// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useLocale, useTranslation } from '@cratis/arc.react';
import { Surface } from '@cratis/components/Common';
import { Message, Tag } from '@cratis/components/Display';
import { UpcomingResets } from './Upcoming';
import { QueryState } from '../../../Design/QueryState';
import { useRefreshOn } from '../../../Design/useRefreshOn';
import { ResetCadence } from '../ResetCadence';
import { formatInstant } from '../../../Farming/money';
import { formatUntil } from '../../agendaItems';
import { agendaText } from '../../agendaText';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import '../../agenda.css';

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
        <Surface as='section' aria-labelledby='resets-title' className='agenda-panel'>
            <h2 id='resets-title' className='agenda-heading'>{text.title}</h2>
            <div role='alert'><Message severity='warn' text={text.verify} live={false} /></div>
            {known.length === 0 && result.hasData && <p className='agenda-text agenda-text--small agenda-secondary'>{text.noRegion}</p>}
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
                <NativeCardTable aria-label={text.title} layout='scroll'>
                    <thead>
                        <tr>{[text.columns.region, text.columns.reset, text.columns.next, text.columns.in, text.columns.rule, text.columns.status].map(h => <th key={h} scope='col'>{h}</th>)}</tr>
                    </thead>
                    <tbody>
                        {shown.map(reset => (
                            <tr key={`${reset.region}:${reset.key}`}>
                                <td>{reset.region.toString()}</td>
                                <td>{reset.cadence === ResetCadence.daily ? text.daily : text.weekly}</td>
                                <td>{formatInstant(reset.nextAt, until.unknown, locale)}</td>
                                <td>{reset.nextAt ? formatUntil(new Date(reset.nextAt), now, until) : until.unknown}</td>
                                <td>{reset.rule}</td>
                                <td><Tag severity={reset.isVerified ? 'success' : 'warn'} value={reset.isVerified ? text.verified : text.verifyChip} /></td>
                            </tr>
                        ))}
                    </tbody>
                </NativeCardTable>
            </QueryState>
        </Surface>
    );
};
