// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useContext, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Alert, Box, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { Guid } from '@cratis/fundamentals';
import { useTranslation } from '@cratis/arc.react';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { notificationsText } from '../notificationsText';
import { CharactersInWorkspace } from '../../Characters/Roster/Directory/Directory';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { panelPadding, stackedFormSx } from '../../Design/responsive';
import { QueryState } from '../../Design/QueryState';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { BrowserNotificationContext } from '../BrowserNotificationContext';
import { NotificationCategory } from '../NotificationCategory';
import { AcknowledgeAlertButton } from './Acknowledging/AcknowledgeAlertButton';
import { AlertsInWorkspace } from './Listing/Listing';

const History = ({ workspaceId }: { workspaceId: Guid }) => {
    const { history: text, categories } = useTranslation(notificationsText);
    const format = useMessageFormat();
    const categoryLabel = (category: string) => categories[category] ?? category;
    const [params, setParams] = useSearchParams();
    const requestedKind = params.get('kind');
    const kind = Object.values(NotificationCategory).find(category => category === requestedKind) ?? '';
    const setKind = (value: string) => setParams(previous => {
        const next = new URLSearchParams(previous);
        if (value) next.set('kind', value);
        else next.delete('kind');
        return next;
    }, { replace: true });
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
    const dateTime = new Intl.DateTimeFormat(format.locale, {
        dateStyle: 'medium', timeStyle: 'short',
        hour12: preferences.timeFormat === 'system' ? undefined : preferences.timeFormat === 'hour12',
    });

    return (
        <Stack gap={2}>
            {notifications?.historyWriteFailed && (
                <Alert severity='warning'>{text.writeFailed}</Alert>
            )}
            <Stack direction={{ xs: 'column', sm: 'row' }} gap={1} sx={stackedFormSx}>
                <TextField select size='small' label={text.kind} value={kind} onChange={event => setKind(event.target.value)} sx={{ minWidth: 140 }}>
                    <MenuItem value=''>{text.allKinds}</MenuItem>
                    {Object.values(NotificationCategory).map(category => (
                        <MenuItem key={category} value={category}>{categoryLabel(category)}</MenuItem>
                    ))}
                </TextField>
                <TextField select size='small' label={text.character} value={character} onChange={event => setCharacter(event.target.value)} sx={{ minWidth: 150 }}>
                    <MenuItem value=''>{text.allCharacters}</MenuItem>
                    {characters.map(entry => <MenuItem key={entry.id.toString()} value={entry.id.toString()}>{entry.name}</MenuItem>)}
                </TextField>
                <TextField select size='small' label={text.status} value={status} onChange={event => setStatus(event.target.value)} sx={{ minWidth: 160 }}>
                    <MenuItem value=''>{text.anyStatus}</MenuItem>
                    <MenuItem value='new'>{text.unacknowledged}</MenuItem>
                    <MenuItem value='acknowledged'>{text.acknowledged}</MenuItem>
                </TextField>
            </Stack>
            <QueryState {...result} isEmpty={!result.data?.length} emptyMessage={text.empty}>
                <Stack component='ul' gap={1} aria-label={text.title} sx={{ listStyle: 'none', m: 0, p: 0 }}>
                    {result.data?.map(alert => (
                        <Box component='li' key={alert.id.toString()} sx={{ border: 1, borderColor: 'divider', borderRadius: 1, p: panelPadding, overflowWrap: 'anywhere' }}>
                            <Typography component='h2' variant='h6'>{alert.title}</Typography>
                            <Typography variant='body2'>{alert.detail}</Typography>
                            <Typography variant='body2' color='text.secondary' sx={{ my: 1 }}>
                                {dateTime.format(new Date(alert.firedAt))} · {categoryLabel(alert.kind)} · {alert.characterId
                                    ? names.get(alert.characterId.toString()) ?? text.unknownCharacter
                                    : text.workspace}
                            </Typography>
                            {alert.acknowledgedAt
                                ? <Typography variant='body2' color='text.secondary'>{format.fill(text.acknowledgedAt, { time: dateTime.format(new Date(alert.acknowledgedAt)) })}</Typography>
                                : <AcknowledgeAlertButton workspaceId={workspaceId} alertId={alert.id} title={alert.title} />}
                        </Box>
                    ))}
                </Stack>
            </QueryState>
        </Stack>
    );
};

export const AlertHistoryPage = () => {
    const { history: text } = useTranslation(notificationsText);
    const { selected, isLoading, isFailed } = useSelectedWorkspace();
    return (
        <Stack gap={2}>
            <Typography component='h1' variant='h1'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {isFailed ? <Alert severity='error'>{text.workspacesFailed}</Alert> : selected
                ? <History key={selected.id.toString()} workspaceId={selected.id} />
                : <Typography role='status'>{isLoading ? text.loadingWorkspaces : text.chooseWorkspace}</Typography>}
        </Stack>
    );
};
