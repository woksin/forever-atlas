// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Alert, Stack, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { ImportBatch, ImportHistory } from '../../Accounts/Import/History/History';

export const SourceHealth = ({ workspace }: { workspace?: Guid }) => {
    const [history] = ImportHistory.when(!!workspace).use(workspace ? { workspaceId: workspace } : undefined);
    const latest = new Map<string, ImportBatch>();
    const connector = new Map<string, ImportBatch>();
    for (const batch of history.data) {
        const current = latest.get(batch.sourceName);
        if (!current || new Date(batch.importedAt) > new Date(current.importedAt)) latest.set(batch.sourceName, batch);
        const synced = connector.get(batch.sourceName);
        if (batch.viaConnector && (!synced || new Date(batch.importedAt) > new Date(synced.importedAt))) connector.set(batch.sourceName, batch);
    }
    if (!workspace) return <Typography color='text.secondary'>Choose a workspace to see its sources.</Typography>;
    if (history.isPerforming && !history.hasData) return <Typography color='text.secondary'>Reading source history…</Typography>;
    if (!history.isSuccess) return <Alert severity='warning'>Source history is unavailable.</Alert>;
    return (
        <Stack gap={1}>
            {latest.size === 0 && <Typography>Last successful import: never.</Typography>}
            {Array.from(latest).map(([name, batch]) => {
                const synced = connector.get(name);
                return <Typography key={name}>
                    {name}{batch.isDemo ? ' (demo)' : ''} · Last successful import: {new Date(batch.importedAt).toLocaleString()} · Snapshot: {new Date(batch.exportedAt).toLocaleString()}
                    {` · Last connector import: ${synced ? new Date(synced.importedAt).toLocaleString() : 'none recorded'}`}
                </Typography>;
            })}
            <Typography variant='body2' color='text.secondary'>These are recorded imports, not live connection status. Use connector status for its last successful sync and doctor for local file checks.</Typography>
        </Stack>
    );
};
