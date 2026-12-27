// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useTranslation } from '@cratis/arc.react';
import { Guid } from '@cratis/fundamentals';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { ErrorCaptureState } from './ErrorCaptureState';
import { ForWorkspace } from './ErrorDigest';
import { errorDigestText } from './errorDigestText';
import './AddonErrorDigestPanel.css';
import '../../../Agenda/agenda.css';

export const AddonErrorDigestPanel = ({ workspaceId }: { workspaceId: string }) => {
    const text = useTranslation(errorDigestText);
    const format = useMessageFormat();
    const [result] = ForWorkspace.use({ workspaceId: Guid.parse(workspaceId) });
    const report = result.data?.report;
    const groups = report?.groups ?? [];
    const emptyMessage = report?.state === ErrorCaptureState.missing ? text.missing :
        report?.state === ErrorCaptureState.recorded ? text.empty :
        report?.state === ErrorCaptureState.unavailable ? text.unavailable : text.unscanned;
    const headings = [text.addon, text.version, text.firstSeen, text.lastSeen, text.occurrences, text.sample];

    return <>
        <h3 className='agenda-heading agenda-heading--sub'>{text.title}</h3>
        <QueryState isPerforming={result.isPerforming} isReady={result.isReady} hasData={result.hasData}
            isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={groups.length === 0} emptyMessage={emptyMessage}>
            {report?.truncated && <p role='status'>{text.truncated}</p>}
            <NativeCardTable aria-label={text.title} layout='scroll'>
                <thead><tr>{headings.map(heading => <th scope='col' key={heading}>{heading}</th>)}</tr></thead>
                <tbody>{groups.map(group => <tr key={group.addon ?? '__unknown__'}>
                    <th scope='row'>{group.addon ?? text.unknownAddon}</th>
                    <td>{group.version ?? text.unknownVersion}</td>
                    <td>{format.dateTime(group.firstSeen)}</td>
                    <td>{format.dateTime(group.lastSeen)}</td>
                    <td>{format.number(group.occurrences)}</td>
                    <td className='addon-error-digest__sample'>
                        {group.sampleMessage}
                        {group.sampleStack && <details>
                            <summary>{text.stack}</summary>
                            <pre>{group.sampleStack}</pre>
                        </details>}
                    </td>
                </tr>)}</tbody>
            </NativeCardTable>
        </QueryState>
    </>;
};
