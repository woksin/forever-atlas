// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { onboardingText } from '../onboardingText';
import { ImportBatch, ImportHistory } from '../../Accounts/Import/History/History';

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
    if (!workspace) return <Typography color='text.secondary'>{text.chooseWorkspace}</Typography>;
    if (history.isPerforming && !history.hasData) return <Typography color='text.secondary'>{text.reading}</Typography>;
    if (!history.isSuccess) return <Alert severity='warning'>{text.unavailable}</Alert>;
    return (
        <Stack gap={1}>
            {latestConnectorImport && <Typography variant='body2' color='text.secondary'>
                {format.fill(text.importNotice, { when: format.dateTime(latestConnectorImport.importedAt) })}
            </Typography>}
            {latest.size === 0 && <Typography>{text.never}</Typography>}
            {Array.from(latest).map(([name, batch]) => {
                const synced = connector.get(name);
                return <Typography key={name}>
                    {format.fill(text.line, { name, demo: batch.isDemo ? text.demo : '', imported: format.dateTime(batch.importedAt), snapshot: format.dateTime(batch.exportedAt) })}
                    {format.fill(text.connector, { value: synced ? format.dateTime(synced.importedAt) : text.noConnector })}
                </Typography>;
            })}
            <Typography variant='body2' color='text.secondary'>{text.note}</Typography>
        </Stack>
    );
};
