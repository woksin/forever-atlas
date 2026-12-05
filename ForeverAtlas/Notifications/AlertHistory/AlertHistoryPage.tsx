// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useState } from 'react';
import { Alert, Box, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { QueryState } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { BrowserNotificationContext } from '../BrowserNotificationContext';
import { NotificationCategory, notificationCategoryLabel } from '../NotificationCategory';
import { AcknowledgeAlertButton } from './Acknowledging/AcknowledgeAlertButton';
import { AlertsInWorkspace } from './Listing/Listing';

const History = ({ workspaceId }: { workspaceId: Guid }) => {
    const [kind, setKind] = useState('');
    const [character, setCharacter] = useState('');
    const [status, setStatus] = useState('');
    const [result] = AlertsInWorkspace.use({
        workspaceId,
        kind: kind || undefined,
        characterId: character ? Guid.parse(character) : undefined,
        acknowledged: status ? status === 'acknowledged' : undefined,
    });
    const [directory] = CharactersInWorkspace.use({ workspaceId });
    const characters = directory.isReady && directory.isSuccess && directory.isAuthorized ? directory.data : [];
    const names = new Map(characters.map(entry => [entry.id.toString(), entry.name]));
    const notifications = useContext(BrowserNotificationContext);
    const { preferences } = useAccessibility();
    const dateTime = new Intl.DateTimeFormat(undefined, {
        dateStyle: 'medium', timeStyle: 'short',
        hour12: preferences.timeFormat === 'system' ? undefined : preferences.timeFormat === 'hour12',
    });

    return (
        <Stack gap={2}>
            {notifications?.historyWriteFailed && (
                <Alert severity='warning'>Some browser alerts could not be saved during this session. The history may be incomplete.</Alert>
            )}
            <Stack direction={{ xs: 'column', sm: 'row' }} gap={1}>
                <TextField select size='small' label='Kind' value={kind} onChange={event => setKind(event.target.value)} sx={{ minWidth: 140 }}>
                    <MenuItem value=''>All kinds</MenuItem>
                    {Object.values(NotificationCategory).map(category => (
                        <MenuItem key={category} value={category}>{notificationCategoryLabel(category)}</MenuItem>
                    ))}
                </TextField>
                <TextField select size='small' label='Character' value={character} onChange={event => setCharacter(event.target.value)} sx={{ minWidth: 150 }}>
                    <MenuItem value=''>All characters</MenuItem>
                    {characters.map(entry => <MenuItem key={entry.id.toString()} value={entry.id.toString()}>{entry.name}</MenuItem>)}
                </TextField>
                <TextField select size='small' label='Status' value={status} onChange={event => setStatus(event.target.value)} sx={{ minWidth: 160 }}>
                    <MenuItem value=''>Any status</MenuItem>
                    <MenuItem value='new'>Unacknowledged</MenuItem>
                    <MenuItem value='acknowledged'>Acknowledged</MenuItem>
                </TextField>
            </Stack>
            <QueryState {...result} isEmpty={!result.data?.length} emptyMessage='No recorded alerts match these filters.'>
                <Stack component='ul' gap={1} sx={{ listStyle: 'none', m: 0, p: 0 }}>
                    {result.data?.map(alert => (
                        <Box component='li' key={alert.id.toString()} sx={{ border: 1, borderColor: 'divider', borderRadius: 1, p: 2, overflowWrap: 'anywhere' }}>
                            <Typography component='h2' variant='h6'>{alert.title}</Typography>
                            <Typography variant='body2'>{alert.detail}</Typography>
                            <Typography variant='body2' color='text.secondary' sx={{ my: 1 }}>
                                {dateTime.format(new Date(alert.firedAt))} · {notificationCategoryLabel(alert.kind)} · {alert.characterId
                                    ? names.get(alert.characterId.toString()) ?? 'Unknown character'
                                    : 'Workspace'}
                            </Typography>
                            {alert.acknowledgedAt
                                ? <Typography variant='body2' color='text.secondary'>Acknowledged {dateTime.format(new Date(alert.acknowledgedAt))}</Typography>
                                : <AcknowledgeAlertButton workspaceId={workspaceId} alertId={alert.id} title={alert.title} />}
                        </Box>
                    ))}
                </Stack>
            </QueryState>
        </Stack>
    );
};

export const AlertHistoryPage = () => {
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <Stack gap={2}>
            <Typography component='h1' variant='h1'>Alert history</Typography>
            <Typography color='text.secondary'>Browser alerts fired while Forever Atlas was open with notifications enabled. Acknowledging them here does not change reminders, watchlist rules or snoozes.</Typography>
            {isFailed ? <Alert severity='error'>Could not load workspaces.</Alert> : selected
                ? <History key={selected.id.toString()} workspaceId={selected.id} />
                : <Typography role='status'>{isLoading ? 'Loading workspaces…' : 'Choose a workspace to see its alert history.'}</Typography>}
        </Stack>
    );
};
