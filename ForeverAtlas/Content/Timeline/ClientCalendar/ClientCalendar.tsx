// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Chip } from '@cratis/components/Display';
import { ClientObservationsInWorkspace } from '../../../Accounts/Import/ClientObservations/Listing';
import { QueryState } from '../../../Design/QueryState';
import { fillTemplate } from '../../../Localization/fillTemplate';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { contentText } from '../../contentText';
import './ClientCalendar.css';

/** Client sightings appear on the timeline, but never enter the verified-fact or forecast pipelines. */
export const ClientCalendar = () => {
    const { calendar: text } = useTranslation(contentText);
    const format = useMessageFormat();
    const { selected } = useSelectedWorkspace();
    const [result] = ClientObservationsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const rows = result.data?.[0]?.calendar ?? [];
    if (!selected) return null;

    return (
        <section className='client-calendar'>
            <h2 className='client-calendar__heading'>{text.heading}</h2>
            <p className='client-calendar__note'>{text.note}</p>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage={text.empty}>
                {/* Keep native row headers: Components 4.82.0 DataTableCore renders body cells as td. */}
                <div className='client-calendar__table-scroll'>
                    <table className='client-calendar__table' aria-label={text.heading}>
                        <thead>
                            <tr>
                                <th scope='col'>{text.event}</th>
                                <th scope='col'>{text.observation}</th>
                                <th scope='col'>{text.reportedEnd}</th>
                            </tr>
                        </thead>
                        <tbody>
                            {rows.map(row => (
                                <tr key={JSON.stringify([row.kind, row.title, row.observedAt, row.reportedEndAt])}>
                                    <th scope='row'>
                                        {row.title} · {row.kind === 'holiday' ? text.holiday : text.world}
                                    </th>
                                    <td>
                                        {fillTemplate(text.reportedActive, { date: new Date(row.observedAt).toISOString().slice(0, 10) })}{' '}
                                        <Chip className='client-calendar__unverified' label={text.unverified} />
                                    </td>
                                    <td>{format.dateTime(row.reportedEndAt)}</td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            </QueryState>
        </section>
    );
};
