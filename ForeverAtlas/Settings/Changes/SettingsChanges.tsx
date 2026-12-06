// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { useId } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Alert, Box, Button, Stack, Typography } from '@mui/material';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { SettingsSectionLink } from '../Search/SettingsSectionLink';
import type { SettingChange, SettingChangeGroup } from './settingChanges';
import { settingsChangesText } from './settingsChangesText';
import { useBrowserSettingChanges } from './useBrowserSettingChanges';
import { useNotificationChanges } from './useNotificationChanges';
import { useRetentionChanges } from './useRetentionChanges';
import { useSettingReset } from './useSettingReset';
import { useWorkspaceChanges } from './useWorkspaceChanges';

interface ChangeRowProps {
    row: SettingChange;
    scope: SettingChangeGroup['scope'];
    busy: boolean;
    onReset: () => void;
}

const ChangeRow = ({ row, scope, busy, onReset }: ChangeRowProps) => {
    const text = useTranslation(settingsChangesText);
    const { fill } = useMessageFormat();
    return (
        <Box component='li' sx={{
            display: 'flex', flexWrap: 'wrap', gap: 1, justifyContent: 'space-between', alignItems: 'center',
            borderBottom: '1px solid var(--atlas-border)', pb: 1,
        }}>
            <Box>
                <SettingsSectionLink path={row.path}>{row.name}</SettingsSectionLink>
                <Typography variant='body2' color='text.secondary'>{text.scope[scope]}</Typography>
            </Box>
            <Button size='small' variant='outlined' disabled={busy} sx={{ minHeight: { xs: 44, sm: 32 } }}
                aria-label={fill(text.resetName, { name: row.name })} onClick={onReset}>{text.reset}</Button>
        </Box>
    );
};

const useChangeGroups = (workspaceId?: Guid, isDemo?: boolean): SettingChangeGroup[] => {
    const browser = useBrowserSettingChanges();
    const workspace = useWorkspaceChanges(workspaceId);
    const notifications = useNotificationChanges(isDemo ? undefined : workspaceId);
    const retention = useRetentionChanges();
    return [browser, ...workspace, ...notifications, retention];
};

const ChangesForSelection = ({ workspaceId, isDemo }: { workspaceId?: Guid; isDemo?: boolean }) => {
    const groups = useChangeGroups(workspaceId, isDemo);
    const { reset, busy, restore } = useSettingReset(groups);
    const text = useTranslation(settingsChangesText);
    const { fill } = useMessageFormat();
    const headingId = useId();
    const loading = groups.some(group => group.status === 'loading');
    const unavailable = groups.some(group => group.status === 'unavailable');
    const rows = groups.flatMap(group => group.rows.map(row => (
        <ChangeRow key={`${group.id}:${row.id}`} row={row} scope={group.scope} busy={busy} onReset={() => void restore(group.id, row)} />
    )));

    return (
        <Stack component='section' aria-labelledby={headingId} spacing={1.5}>
            <Typography id={headingId} variant='h2' component='h2' sx={{ fontSize: 18 }}>{text.title}</Typography>
            {unavailable && <Alert severity='warning'>{text.unavailable}</Alert>}
            {loading && <Typography role='status' color='text.secondary'>{text.loading}</Typography>}
            {rows.length > 0
                ? <Stack component='ul' spacing={1} sx={{ listStyle: 'none', my: 0, pl: 0, maxWidth: 720 }}>{rows}</Stack>
                : !loading && !unavailable && <Typography color='text.secondary'>{text.empty}</Typography>}
            <Box role='status'>
                {reset && busy && fill(text.resetting, { name: reset.name })}
                {reset?.phase === 'done' && fill(text.resetDone, { name: reset.name })}
            </Box>
            {reset?.phase === 'failed' && <Alert severity='error'>{fill(text.resetFailed, { name: reset.name })}</Alert>}
        </Stack>
    );
};

export const SettingsChanges = () => {
    const { selected } = useSelectedWorkspace();
    return <ChangesForSelection key={selected?.id.toString()} workspaceId={selected?.id} isDemo={selected?.isDemo} />;
};
