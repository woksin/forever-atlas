// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

import { stackedFormSx } from '../../Design/responsive';
import { useEffect, useState } from 'react';
import { useTranslation } from '@cratis/arc.react';
import { Link as RouterLink } from 'react-router-dom';
import { Alert, Box, Button, FormControlLabel, FormHelperText, MenuItem, Stack, Switch, TextField, Typography } from '@mui/material';
import { useAccessibility } from '../../Design/AccessibilityContext';
import { RowDensity } from '../../Design/DevicePreferences';
import { ContrastPreference, DisplayPreferences, MotionPreference, TimePreference, formatDateTime, textScaleSteps } from '../../Design/DisplayPreferences';
import { useCommandRunner } from '../../Farming/useCommandRunner';
import { useSelectedWorkspace } from '../../Workspaces/Workspace/Listing/useSelectedWorkspace';
import { settingsText } from '../settingsText';
import { useMessageFormat } from '../../Localization/useMessageFormat';
import { SetAccessibilityPreferences } from './Preferences/Preferences';
import { contrastToServer, motionToServer, timeToServer } from './preferenceMapping';

const AccessibilityForm = ({ workspaceId, initial }: { workspaceId: string; initial: DisplayPreferences }) => {
    const { accessibility: text } = useTranslation(settingsText);
    const format = useMessageFormat();
    const [command] = SetAccessibilityPreferences.use();
    const runner = useCommandRunner();
    const [draft, setDraft] = useState(initial);
    const [saved, setSaved] = useState(false);
    // The stored preferences can arrive after the form first renders, and change when saved.
    useEffect(() => setDraft(initial), [initial]);
    const change = (patch: Partial<DisplayPreferences>) => { setDraft(current => ({ ...current, ...patch })); setSaved(false); };

    const save = async () => {
        const done = await runner.run(() => {
            command.workspaceId = workspaceId as never;
            command.reducedMotion = motionToServer[draft.reducedMotion];
            command.contrast = contrastToServer[draft.contrast];
            command.textScalePercent = draft.textScalePercent;
            command.timeFormat = timeToServer[draft.timeFormat];
            return command.execute();
        }, text.saveFailed);
        setSaved(done);
    };

    return (
        <Stack spacing={2.5} sx={{ maxWidth: 520, ...stackedFormSx }}>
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
            <Box sx={stackedFormSx}><Button variant='contained' disabled={runner.busy} onClick={save}>{text.save}</Button></Box>
            <Box role='status'>{saved && <Alert severity='success'>{text.saved}</Alert>}</Box>
            {runner.error && <Alert severity='error'>{runner.error}</Alert>}
        </Stack>
    );
};

const DeviceForm = () => {
    const { accessibility: { device: text } } = useTranslation(settingsText);
    const { device, setDevice } = useAccessibility();

    return (
        <Stack spacing={2.5} sx={{ maxWidth: 520, ...stackedFormSx }} component='section' aria-label={text.title}>
            <Typography variant='h2' component='h2'>{text.title}</Typography>
            <Typography color='text.secondary'>{text.intro}</Typography>
            <TextField select label={text.density} value={device.rowDensity} onChange={e => setDevice({ ...device, rowDensity: e.target.value as RowDensity })}
                helperText={text.densityHelp}>
                <MenuItem value='standard'>{text.densityStandard}</MenuItem>
                <MenuItem value='compact'>{text.densityCompact}</MenuItem>
                <MenuItem value='relaxed'>{text.densityRelaxed}</MenuItem>
            </TextField>
            <Box>
                <FormControlLabel label={text.chipIcons}
                    control={<Switch checked={device.chipIcons} onChange={e => setDevice({ ...device, chipIcons: e.target.checked })} />} />
                <FormHelperText>{text.chipIconsHelp}</FormHelperText>
            </Box>
        </Stack>
    );
};

export const AccessibilitySettingsPage = () => {
    const { accessibility: text } = useTranslation(settingsText);
    const { selected } = useSelectedWorkspace();
    const { preferences } = useAccessibility();
    const workspaceId = selected?.id.toString();

    return (
        <Stack spacing={2.5}>
            <Typography variant='h1' component='h1'>{text.title}</Typography>
            <Box><Button component={RouterLink} to='/settings'>{text.back}</Button></Box>
            <Typography color='text.secondary'>{text.intro}</Typography>
            {workspaceId
                ? <AccessibilityForm key={workspaceId} workspaceId={workspaceId} initial={preferences} />
                : <Alert severity='info'>{text.noWorkspace}</Alert>}
            <DeviceForm />
            <Typography variant='body2' color='text.secondary'>{text.languageNote}</Typography>
        </Stack>
    );
};
