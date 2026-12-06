// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { stackedFormSx } from '../../Design/responsive';
import { useEffect, useMemo, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import type { Guid } from '@cratis/fundamentals';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, FormControlLabel, FormHelperText, MenuItem, Stack, Switch, TextField, Typography } from '@mui/material';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { ContrastPreference, DisplayPreferences, MotionPreference, RowDensity, TimePreference, defaultDisplayPreferences, formatDateTime, textScaleSteps } from '../../Design/DisplayPreferences';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { settingsText } from '../settingsText';
import { settingsChangesText } from '../Changes/settingsChangesText';
import { settingsAnchorSx, useSettingsAnchor } from '../Search/useSettingsAnchor';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { QueryState } from '../../Design/QueryState';
import { ResetAccessibilityPreferences } from './Resetting/Resetting';
import { AccessibilityForWorkspace, SetAccessibilityPreferences } from './Preferences/Preferences';
import { contrastToServer, densityToServer, displayFromServer, motionToServer, timeToServer } from './preferenceMapping';

const DisplayFields = ({ draft, change }: { draft: DisplayPreferences; change: (patch: Partial<DisplayPreferences>) => void }) => {
    const { accessibility: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    return (
        <>
            <TextField select label={text.motion} value={draft.reducedMotion} onChange={e => change({ reducedMotion: e.target.value as MotionPreference })}
                helperText={text.motionHelp}>
                <MenuItem value='system'>{text.followSystem}</MenuItem>
                <MenuItem value='on'>{text.on}</MenuItem>
                <MenuItem value='off'>{text.off}</MenuItem>
            </TextField>
            <TextField select label={text.contrast} value={draft.contrast} onChange={e => change({ contrast: e.target.value as ContrastPreference })}
                helperText={text.contrastHelp}>
                <MenuItem value='standard'>{text.standard}</MenuItem>
                <MenuItem value='high'>{text.high}</MenuItem>
            </TextField>
            <TextField select label={text.textSize} value={draft.textScalePercent} onChange={e => change({ textScalePercent: Number(e.target.value) })}
                helperText={text.textSizeHelp}>
                {textScaleSteps.map(step => <MenuItem key={step} value={step}>{step}%</MenuItem>)}
            </TextField>
            <TextField select label={text.timeFormat} value={draft.timeFormat} onChange={e => change({ timeFormat: e.target.value as TimePreference })}
                helperText={format.fill(text.timeExample, { example: formatDateTime(new Date(2026, 0, 31, 17, 5), draft.timeFormat) })}>
                <MenuItem value='system'>{text.followSystem}</MenuItem>
                <MenuItem value='hour24'>{text.hour24}</MenuItem>
                <MenuItem value='hour12'>{text.hour12}</MenuItem>
            </TextField>
            <TextField select label={text.device.density} value={draft.rowDensity} onChange={e => change({ rowDensity: e.target.value as RowDensity })}
                helperText={text.device.densityHelp}>
                <MenuItem value='standard'>{text.device.densityStandard}</MenuItem>
                <MenuItem value='compact'>{text.device.densityCompact}</MenuItem>
                <MenuItem value='relaxed'>{text.device.densityRelaxed}</MenuItem>
            </TextField>
            <Box>
                <FormControlLabel label={text.device.chipIcons}
                    control={<Switch checked={draft.chipIcons} onChange={e => change({ chipIcons: e.target.checked })} />} />
                <FormHelperText>{text.device.chipIconsHelp}</FormHelperText>
            </Box>
        </>
    );
};

const WorkspaceForm = ({ workspaceId }: { workspaceId: Guid }) => {
    const { accessibility: text } = useTranslation(settingsText);
    const [query] = AccessibilityForWorkspace.use({ workspaceId });
    const [command] = SetAccessibilityPreferences.use();
    const [resetCommand] = ResetAccessibilityPreferences.use();
    const runner = useCommandRunner();
    const stored = query.data[0];
    const initial = useMemo(() => stored ? displayFromServer(stored) : defaultDisplayPreferences, [stored]);
    const [draft, setDraft] = useState(initial);
    const [saved, setSaved] = useState(false);
    useEffect(() => setDraft(initial), [initial]);
    const change = (patch: Partial<DisplayPreferences>) => { setDraft(current => ({ ...current, ...patch })); setSaved(false); };

    const save = async () => {
        const done = await runner.run(() => {
            command.workspaceId = workspaceId;
            command.reducedMotion = motionToServer[draft.reducedMotion];
            command.contrast = contrastToServer[draft.contrast];
            command.textScalePercent = draft.textScalePercent;
            command.timeFormat = timeToServer[draft.timeFormat];
            command.rowDensity = densityToServer[draft.rowDensity];
            command.chipIcons = draft.chipIcons;
            return command.execute();
        }, text.saveFailed);
        setSaved(done);
    };

    const reset = async () => {
        setSaved(false);
        const done = await runner.run(() => {
            resetCommand.workspaceId = workspaceId;
            return resetCommand.execute();
        }, text.saveFailed);
        if (done) setDraft(defaultDisplayPreferences);
    };

    return (
        <QueryState {...query} isEmpty={false}>
            <Stack spacing={2.5} sx={{ maxWidth: 520, ...stackedFormSx }}>
                <DisplayFields draft={draft} change={change} />
                <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
                    <Button variant='contained' disabled={runner.busy} onClick={save}>{text.save}</Button>
                    <Button disabled={runner.busy || !stored} onClick={reset}>{text.resetWorkspace}</Button>
                </Stack>
                <Box role='status'>{saved && <Alert severity='success'>{text.saved}</Alert>}</Box>
                {runner.error && <Alert severity='error'>{runner.error}</Alert>}
            </Stack>
        </QueryState>
    );
};

const DeviceForm = () => {
    const { accessibility: { device: text } } = useTranslation(settingsText);
    const { device, preferences, resolved, setDevice } = useAccessibility();
    return (
        <Stack spacing={2.5} sx={{ maxWidth: 520, ...settingsAnchorSx, ...stackedFormSx }} component='section' id='device-display' tabIndex={-1} aria-label={text.title}>
            <Typography variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {device ? <>
                <Alert severity='info'>{text.active}</Alert>
                <DisplayFields draft={preferences} change={patch => setDevice({ ...device, ...patch })} />
                <Box><Button variant='outlined' onClick={() => setDevice(undefined)}>{text.reset}</Button></Box>
            </> : <Box><Button variant='outlined' onClick={() => setDevice({ ...preferences, contrast: resolved.highContrast ? 'high' : 'standard' })}>{text.enable}</Button></Box>}
        </Stack>
    );
};

export const AccessibilitySettingsPage = () => {
    const { accessibility: text } = useTranslation(settingsText);
    const { workspaceDisplay } = useTranslation(settingsChangesText);
    const { selected } = useSelectedWorkspace();
    const workspaceId = selected?.id;
    useSettingsAnchor(workspaceId?.toString());

    return (
        <Stack spacing={2.5}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Box><Button component={RouterLink} to='/settings'>{text.back}</Button></Box>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {workspaceId
                ? <Box component='section' id='workspace-display' tabIndex={-1} aria-label={workspaceDisplay} sx={settingsAnchorSx}>
                    <WorkspaceForm key={workspaceId.toString()} workspaceId={workspaceId} />
                </Box>
                : <Alert severity='info'>{text.noWorkspace}</Alert>}
            <DeviceForm />
            <Typography variant='body2' color='text.secondary'>{text.languageNote}</Typography>
        </Stack>
    );
};
