// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { Box, Stack, TableBody, TableCell, TableHead, TableRow, Typography } from '@mui/material';
import { useTranslation } from '@cratis/arc.react';
import { CardTable } from '../../../Design/CardTable';
import { QueryState } from '../../../Design/QueryState';
import { useMessageFormat } from '../../../Localization/useMessageFormat';
import { LocalStorageOverview, type StorageOverview } from './Overview';
import { useSelectedWorkspace } from '../../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { BeforeUpdateBackupCard } from '../BackupCard/BeforeUpdateBackupCard';
import { LocalBackupsCard } from '../Backups/LocalBackupsCard';
import { RetentionPanel } from '../Pruning/RetentionPanel';
import { storageText } from './storageText';
import { settingsAnchorSx, useSettingsAnchor } from '../../Search/useSettingsAnchor';

const StoreSizes = ({ stores, number }: { stores: StorageOverview['stores']; number: Intl.NumberFormat }) => {
    const text = useTranslation(storageText);
    return (
        <Box component='section'>
            <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.sqlite}</Typography>
            <Typography color='text.secondary'>{text.sqliteNote}</Typography>
            {stores.length === 0 ? <Typography role='status'>{text.storesUnavailable}</Typography> :
                <CardTable size='small' aria-label={text.sqlite}>
                    <TableHead><TableRow>
                        <TableCell>{text.store}</TableCell>
                        <TableCell>{text.kind}</TableCell>
                        <TableCell align='right'>{text.size}</TableCell>
                    </TableRow></TableHead>
                    <TableBody>{stores.map(store => (
                        <TableRow key={`${store.isReadModel}:${store.name}`}>
                            <TableCell component='th' scope='row' sx={{ overflowWrap: 'anywhere' }}>{store.name}</TableCell>
                            <TableCell>{store.isAnalytical ? text.analytical : store.isReadModel ? text.readModels : text.chronicle}</TableCell>
                            <TableCell align='right'>{store.bytes == null ? text.sizeUnavailable : number.format(store.bytes)}</TableCell>
                        </TableRow>
                    ))}</TableBody>
                </CardTable>}
        </Box>
    );
};

const EventCounts = ({ overview, number }: { overview: StorageOverview; number: Intl.NumberFormat }) => {
    const text = useTranslation(storageText);
    return (
        <Box component='section'>
            <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.events}</Typography>
            <Typography color='text.secondary'>{text.eventsNote}</Typography>
            {!overview.eventCountsAvailable ? <Typography role='status'>{text.eventsUnavailable}</Typography> :
                overview.eventCounts.length === 0 ? <Typography role='status'>{text.noEvents}</Typography> :
                    <CardTable size='small' aria-label={text.events}>
                        <TableHead><TableRow>
                            <TableCell>{text.eventType}</TableCell>
                            <TableCell>{text.source}</TableCell>
                            <TableCell align='right'>{text.count}</TableCell>
                        </TableRow></TableHead>
                        <TableBody>{overview.eventCounts.map(row => (
                            <TableRow key={`${row.category ?? ''}:${row.source ?? ''}`}>
                                <TableCell component='th' scope='row' sx={{ overflowWrap: 'anywhere' }}>{row.category ?? text.unknownType}</TableCell>
                                <TableCell sx={{ overflowWrap: 'anywhere' }}>{row.source ?? text.unnamed}</TableCell>
                                <TableCell align='right'>{number.format(row.count)}</TableCell>
                            </TableRow>
                        ))}</TableBody>
                    </CardTable>}
        </Box>
    );
};

export const StoragePage = () => {
    const text = useTranslation(storageText);
    const { locale } = useMessageFormat();
    const number = new Intl.NumberFormat(locale);
    const [result] = LocalStorageOverview.use();
    const overview = result.data;
    const { selected, workspaces, select } = useSelectedWorkspace();
    const workspaceId = selected?.id.toString();
    useSettingsAnchor();

    return (
        <Stack spacing={3}>
            <Stack spacing={3} className='atlas-no-print'>
                <Box>
                    <Typography variant='h1' component='h1'>{text.title}</Typography>
                    <Typography color='text.secondary'>{text.intro}</Typography>
                </Box>
                <QueryState {...result} hasData={result.hasData} isEmpty={!overview} emptyMessage={text.unavailable}>
                    {overview && <>
                        <StoreSizes stores={overview.stores} number={number} />
                        <EventCounts overview={overview} number={number} />
                    </>}
                </QueryState>
                <Box component='section'>
                    <Typography variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.connector}</Typography>
                    <Typography color='text.secondary'>{text.connectorUnavailable}</Typography>
                </Box>
                <Box component='section' id='retention' tabIndex={-1} aria-labelledby='retention-heading' sx={settingsAnchorSx}>
                    <Typography id='retention-heading' variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.retention}</Typography>
                    <RetentionPanel />
                    <Typography color='text.secondary' sx={{ mt: 2 }}>{text.deletion}</Typography>
                </Box>
            </Stack>
            <LocalBackupsCard names={new Map(workspaces.map(workspace => [workspace.id.toString(), workspace.name]))} onRestored={select} />
            <BeforeUpdateBackupCard key={workspaceId} workspaceId={workspaceId} />
        </Stack>
    );
};
