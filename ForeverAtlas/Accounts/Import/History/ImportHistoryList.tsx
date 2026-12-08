// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Tag } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { accountsText } from '../../accountsText';
import { ImportHistory } from './History';
import { NativeCardTable } from '../../../Design/NativeCardTable';
import { QueryState } from '../../../Design/QueryState';

export const ImportHistoryList = ({ workspaceId }: { workspaceId?: string }) => {
    const { history: text } = useTranslation(accountsText);
    const format = useMessageFormat();
    const [result] = ImportHistory.when(!!workspaceId).use(workspaceId ? { workspaceId: Guid.parse(workspaceId) } : undefined);
    return (
        <QueryState isReady={result.isReady} isPerforming={result.isPerforming} hasData={result.hasData} isAuthorized={result.isAuthorized} isSuccess={result.isSuccess} isEmpty={result.data.length === 0} emptyMessage={text.empty}>
            <NativeCardTable layout='scroll' aria-label={text.ariaLabel}>
                <thead><tr>{text.headings.map(h => <th key={h} scope='col'>{h}</th>)}</tr></thead>
                <tbody>
                    {result.data.map(b => (
                        <tr key={b.id.toString()}>
                            <th scope='row'>{b.sourceName} {b.sourceVersion}</th>
                            <td>{format.dateTime(b.exportedAt)}</td>
                            <td>{format.dateTime(b.importedAt)}</td>
                            <td>{b.characterCount}</td>
                            <td>{b.isDemo && <Tag severity='warn' value={text.demoData} />}</td>
                        </tr>
                    ))}
                </tbody>
            </NativeCardTable>
        </QueryState>
    );
};
