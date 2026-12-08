// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { ClientObservationsInWorkspace } from '../../Accounts/Import/ClientObservations/Listing';
import { QueryState } from '../../Design/QueryState';
import { NativeCardTable } from '../../Design/NativeCardTable';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { apiCapabilityText } from './apiCapabilityText';
import './Coverage.css';

/** Unverified diagnostic metadata, not a compatibility or collection coverage guarantee. */
export const ApiCapabilityProbe = () => {
    const text = useTranslation(apiCapabilityText);
    const format = useMessageFormat();
    const { selected } = useSelectedWorkspace();
    const [result] = ClientObservationsInWorkspace.when(!!selected).use(selected ? { workspaceId: selected.id } : undefined);
    const rows = result.data?.[0]?.capabilities ?? [];
    const groups: Record<string, string> = text.groups;
    const states: Record<string, string> = text.states;
    if (!selected) return null;

    return (
        <section className='coverage-section'>
            <h2 className='coverage-section__heading'>{text.heading}</h2>
            <p className='coverage-section__note'>{text.note}</p>
            <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess}
                isEmpty={rows.length === 0} emptyMessage={text.empty}>
                <NativeCardTable aria-label={text.heading} layout='scroll'>
                        <thead>
                            <tr>
                                <th scope='col'>{text.group}</th>
                                <th scope='col'>{text.state}</th>
                                <th scope='col'>{text.firstSeen}</th>
                                <th scope='col'>{text.lastSeen}</th>
                            </tr>
                        </thead>
                        <tbody>
                            {rows.map(row => (
                                <tr key={`${row.group}:${row.state}`}>
                                    <th scope='row'>{groups[row.group] ?? row.group}</th>
                                    <td>{states[row.state] ?? row.state}</td>
                                    <td>{format.dateTime(row.firstSeenAt)}</td>
                                    <td>{format.dateTime(row.lastSeenAt)}</td>
                                </tr>
                            ))}
                        </tbody>
                </NativeCardTable>
            </QueryState>
        </section>
    );
};
