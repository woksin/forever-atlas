// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Message } from '@cratis/components/Display';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { onboardingText } from '../onboardingText';
import { ImportBatch, ImportHistory } from '../../Accounts/Import/History/History';
import './SourceHealth.css';

export const SourceHealth = ({ workspace }: { workspace?: Guid }) => {
    const { sourceHealth: text } = useTranslation(onboardingText);
    const format = useMessageFormat();
    const [history] = ImportHistory.when(!!workspace).use(workspace ? { workspaceId: workspace } : undefined);
    const latest = new Map<string, ImportBatch>();
    const connector = new Map<string, ImportBatch>();
    let latestConnectorImport: ImportBatch | undefined;
    for (const batch of history.data) {
        const current = latest.get(batch.sourceName);
        if (!current || new Date(batch.importedAt) > new Date(current.importedAt)) latest.set(batch.sourceName, batch);
        if (!batch.viaConnector) continue;
        const synced = connector.get(batch.sourceName);
        if (!synced || new Date(batch.importedAt) > new Date(synced.importedAt)) connector.set(batch.sourceName, batch);
        if (!batch.isDemo && (!latestConnectorImport || new Date(batch.importedAt) > new Date(latestConnectorImport.importedAt))) latestConnectorImport = batch;
    }
    if (!workspace) return <p className='source-health__copy source-health__muted'>{text.chooseWorkspace}</p>;
    if (history.isPerforming && !history.hasData) return <p className='source-health__copy source-health__muted'>{text.reading}</p>;
    if (!history.isSuccess) return (
        <div role='alert'>
            <Message severity='warn' live={false} text={text.unavailable} className='source-health__warning' />
        </div>
    );
    return (
        <div className='source-health'>
            {latestConnectorImport && <p className='source-health__copy source-health__caption'>
                {format.fill(text.importNotice, { when: format.dateTime(latestConnectorImport.importedAt) })}
            </p>}
            {latest.size === 0 && <p className='source-health__copy'>{text.never}</p>}
            {Array.from(latest).map(([name, batch]) => {
                const synced = connector.get(name);
                return <p className='source-health__copy' key={name}>
                    {format.fill(text.line, { name, demo: batch.isDemo ? text.demo : '', imported: format.dateTime(batch.importedAt), snapshot: format.dateTime(batch.exportedAt) })}
                    {format.fill(text.connector, { value: synced ? format.dateTime(synced.importedAt) : text.noConnector })}
                </p>;
            })}
            <p className='source-health__copy source-health__caption'>{text.note}</p>
        </div>
    );
};
